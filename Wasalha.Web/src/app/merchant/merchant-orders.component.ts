import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AdminDialogComponent } from '../admin/admin-dialog.component';
import type { Page } from '../admin/admin-api';
import { errorMessage, type Choice } from '../api';
import { LanguageService } from '../language.service';
import { orderStatuses, payers, returnStatuses, returnTypes, sensitivities, type ReturnOrder } from '../delivery-workflow';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { MerchantApi, type MerchantOrder } from './merchant-api';
import { OrderTrackingComponent, type OrderTracking } from '../order-tracking.component';

type Panel = 'details' | 'retry' | 'return';

@Component({
  imports: [FormsModule, RouterLink, AdminDialogComponent, OrderTrackingComponent, SelectFieldComponent],
  templateUrl: './merchant-orders.component.html',
  styles: `
    .workflow-actions { display: flex; flex-wrap: wrap; gap: 8px; margin-block: 12px; }
    .workflow-filters { margin-block-end: 16px; }
    .workflow-returns { padding-inline-start: 20px; }
    .workflow-returns li { margin-block-end: 8px; }
    .workflow-lines { grid-column: 1 / -1; display: grid; gap: 8px; }
    .workflow-lines label { display: grid; gap: 4px; }
    .workflow-item { display: grid; grid-template-columns: 2fr 1fr 1fr auto; gap: 8px; align-items: end; }
    @media (max-width: 520px) { .workflow-item { grid-template-columns: 1fr 1fr; } }
  `
})
export class MerchantOrdersComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(MerchantApi);
  private readonly route = inject(ActivatedRoute);
  readonly employee = this.route.snapshot.data['employeeView'] === true;
  readonly returnsView = this.route.snapshot.data['returnsView'] === true;
  readonly title = this.returnsView ? 'المرتجعات' : this.employee ? 'طلبات الأنشطة المسندة' : 'طلبات التاجر';
  readonly page = signal<Page<MerchantOrder> | null>(null);
  readonly returnPage = signal<Page<ReturnOrder> | null>(null);
  readonly businesses = signal<Choice[]>([]);
  readonly filterError = signal('');
  readonly openError = signal('');
  readonly openingOrder = signal<number | null>(null);
  readonly selected = signal<MerchantOrder | null>(null);
  readonly returns = signal<ReturnOrder[]>([]);
  readonly loading = signal(false);
  readonly loadingReturns = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly returnError = signal('');
  readonly actionError = signal('');
  readonly success = signal('');
  readonly panel = signal<Panel>('details');
  readonly tracking = signal<OrderTracking | null>(null);
  readonly trackingLoading = signal(false);
  readonly trackingError = signal('');
  readonly orderStatuses = orderStatuses;
  readonly returnStatuses = returnStatuses;
  readonly returnTypes = returnTypes;
  readonly payers = payers;
  readonly openReturn = (item: ReturnOrder) => item.deliveryStatus < 3;
  readonly sensitivities = sensitivities;
  readonly businessOptions = computed<SelectOption[]>(() => [{ id: 0, name: 'كل الأنشطة المتاحة' }, ...this.businesses()]);
  readonly returnStatusOptions: SelectOption[] = [{ id: null, name: 'كل الحالات' }, ...returnStatuses.map((name, id) => ({ id, name }))];
  readonly returnTypeOptions: SelectOption[] = returnTypes.map((name, id) => ({ id, name }));
  readonly paymentMethodOptions: SelectOption[] = [{ id: 1, name: 'خارج النظام' }, { id: 0, name: 'نقدًا عن طريق المندوب' }];
  readonly sensitivityOptions: SelectOption[] = sensitivities.map((name, id) => ({ id, name }));
  readonly payerOptions: SelectOption[] = payers.map((name, id) => ({ id, name }));
  readonly retryTarget = signal<ReturnOrder | null>(null);
  returnStatus = 2;
  payer = 1;
  paymentMethod = 1;
  reason = '';
  refundAmount = 0;
  exchangeAmount = 0;
  quantities: Record<number, number | null> = {};
  exchangeItems: { itemType: string; quantity: number | null; sensitivity: number }[] = [];
  private returnRequest = 0;
  private trackingRequest = 0;
  private listRequest = 0;
  businessId = 0;
  returnFilter: number | null = null;

  constructor() {
    void this.load(1);
    void this.loadBusinesses();
  }

  async loadBusinesses() {
    this.filterError.set('');
    try {
      this.businesses.set(await (this.employee ? this.api.employeeOrderChoices() : this.api.businessChoices()));
    } catch (error) {
      this.filterError.set(errorMessage(error));
    }
  }

  async load(index: number) {
    const request = ++this.listRequest;
    this.loading.set(true);
    this.error.set('');
    this.openError.set('');
    try {
      const business = this.businessId || undefined;
      if (this.returnsView) {
        const result = await this.api.businessReturns(index, business, this.returnFilter ?? undefined);
        if (request === this.listRequest) this.returnPage.set(result);
      } else {
        const result = await this.api.orders(index, business);
        if (request === this.listRequest) this.page.set(result);
      }
    } catch (error) {
      if (request === this.listRequest) this.error.set(errorMessage(error));
    } finally {
      if (request === this.listRequest) this.loading.set(false);
    }
  }

  async openReturnOrder(orderId: number) {
    if (this.openingOrder() !== null) return;
    const request = this.listRequest;
    this.openingOrder.set(orderId);
    this.openError.set('');
    try {
      const order = await this.api.order(orderId);
      if (request === this.listRequest) this.open(order);
    } catch (error) {
      if (request === this.listRequest) this.openError.set(errorMessage(error));
    } finally {
      this.openingOrder.set(null);
    }
  }

  open(order: MerchantOrder) {
    this.success.set('');
    this.selected.set(order);
    this.panel.set('details');
    this.actionError.set('');
    this.returns.set([]);
    void this.loadReturns(order);
    void this.loadTracking(order);
  }

  async loadTracking(order: MerchantOrder) {
    const request = ++this.trackingRequest;
    this.tracking.set(null);
    this.trackingError.set('');
    this.trackingLoading.set(true);
    try {
      const data = await this.api.orderTracking(order.id);
      if (request === this.trackingRequest) this.tracking.set(data);
    } catch (error) {
      if (request === this.trackingRequest) this.trackingError.set(errorMessage(error));
    } finally {
      if (request === this.trackingRequest) this.trackingLoading.set(false);
    }
  }

  async loadReturns(order: MerchantOrder) {
    const request = ++this.returnRequest;
    this.returnError.set('');
    this.loadingReturns.set(true);
    try {
      const rows = await this.api.orderReturns(order.id);
      if (request === this.returnRequest) this.returns.set(rows);
    } catch (error) {
      if (request === this.returnRequest) this.returnError.set(errorMessage(error));
    } finally {
      if (request === this.returnRequest) this.loadingReturns.set(false);
    }
  }

  close() {
    this.returnRequest++;
    this.trackingRequest++;
    this.selected.set(null);
  }

  begin(panel: Panel, order: MerchantOrder, target: ReturnOrder | null = null) {
    if (this.employee) return;
    this.panel.set(panel);
    this.retryTarget.set(target);
    this.actionError.set('');
    this.payer = 1;
    this.reason = '';
    this.returnStatus = 2;
    this.paymentMethod = 1;
    this.refundAmount = order.orderPrice;
    this.exchangeAmount = 0;
    this.quantities = {};
    this.exchangeItems = [{ itemType: '', quantity: 1, sensitivity: 0 }];
  }

  addItem() {
    if (this.exchangeItems.length < 25) this.exchangeItems.push({ itemType: '', quantity: 1, sensitivity: 0 });
  }

  async save(order: MerchantOrder) {
    if (this.employee || this.busy()) return;
    this.actionError.set('');
    this.busy.set(true);
    try {
      if (this.panel() === 'retry') {
        const target = this.retryTarget();
        await this.api.retryOrder(target?.id ?? order.id, this.payer, this.reason.trim(), !!target);
        this.success.set('تم طلب محاولة جديدة. في انتظار إسناد الإدارة.');
      } else {
        const items = order.items.map(item => ({ itemType: item.itemType, sensitivity: item.sensitivity,
          quantityReturned: this.quantities[item.id] ?? 0 }));
        const exchange = this.exchangeItems.map(item => ({ ...item, itemType: item.itemType.trim(), quantity: item.quantity ?? 0 }));
        if (items.some((item, index) => !Number.isInteger(item.quantityReturned) || item.quantityReturned < 0
          || item.quantityReturned > order.items[index].quantity)
          || (this.returnStatus !== 2 && !items.some(item => item.quantityReturned > 0))
          || (this.returnStatus === 0 && (!exchange.length || exchange.some(item => !item.itemType
            || !Number.isInteger(item.quantity) || item.quantity < 1)))) {
          this.actionError.set('راجع الكميات وبنود المرتجع أو الاستبدال.');
          return;
        }
        await this.api.createReturn({
          orderId: order.id, returnStatus: this.returnStatus, payer: this.payer, paymentMethod: this.paymentMethod,
          reason: this.reason.trim(), refundAmount: this.returnStatus === 2 ? order.orderPrice : this.refundAmount,
          exchangeAmount: this.returnStatus === 0 ? this.exchangeAmount : 0,
          returnItems: this.returnStatus === 2 ? [] : items.filter(item => item.quantityReturned > 0),
          exchangeItems: this.returnStatus === 0 ? exchange : []
        });
        this.success.set('تم إنشاء المرتجع. في انتظار إسناد الإدارة.');
      }
      this.close();
      await this.load((this.returnsView ? this.returnPage() : this.page())?.pageIndex ?? 1);
    } catch (error) { this.actionError.set(errorMessage(error)); }
    finally { this.busy.set(false); }
  }
}
