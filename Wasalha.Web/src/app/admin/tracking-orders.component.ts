import { LanguageService } from '../language.service';
import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { errorMessage } from '../api';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { orderStatuses } from '../delivery-workflow';
import { OrderTrackingComponent, type OrderTracking, type TrackingOrder } from '../order-tracking.component';
import { AdminApi, type Page } from './admin-api';
import { AdminDialogComponent } from './admin-dialog.component';

@Component({
  imports: [DatePipe, FormsModule, AdminDialogComponent, OrderTrackingComponent, SelectFieldComponent],
  templateUrl: './tracking-orders.component.html'
})
export class TrackingOrdersComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(AdminApi);
  readonly rows = signal<Page<TrackingOrder> | null>(null);
  readonly loading = signal(true);
  readonly error = signal('');
  readonly order = signal<TrackingOrder | null>(null);
  readonly tracking = signal<OrderTracking | null>(null);
  readonly detailLoading = signal(false);
  readonly detailError = signal('');
  readonly transferOpen = signal(false);
  readonly transferLoading = signal(false);
  readonly transferSaving = signal(false);
  readonly transferError = signal('');
  readonly transferOptions = signal<Awaited<ReturnType<AdminApi['transferOptions']>> | null>(null);
  readonly transferredOrderId = signal<number | null>(null);
  readonly statuses = orderStatuses;
  readonly statusOptions: SelectOption[] = [{ id: '', name: 'كل الحالات' },
    ...orderStatuses.map((name, id) => ({ id: String(id), name }))];
  readonly courierOptions = computed<SelectOption[]>(() => [{ id: '', name: 'اختر مندوبًا' },
    ...(this.transferOptions()?.couriers ?? []).map(item => ({ id: String(item.id), name: item.name }))]);
  statusFilter = '';
  transferTarget = '';
  private search = '';
  private status = '';
  private listRequest = 0;
  private detailRequest = 0;

  constructor() { void this.load(); }

  filter(event: Event, search: string, status: string) {
    event.preventDefault();
    this.search = search.trim();
    this.status = status;
    void this.load();
  }

  async load(page = 1) {
    const request = ++this.listRequest;
    this.loading.set(true);
    this.error.set('');
    try {
      const rows = await this.api.trackingOrders(page, this.search, this.status);
      if (request === this.listRequest) this.rows.set(rows);
    } catch (error) {
      if (request === this.listRequest) this.error.set(errorMessage(error));
    } finally {
      if (request === this.listRequest) this.loading.set(false);
    }
  }

  async open(row: TrackingOrder) {
    if (this.order()?.id !== row.id) this.transferredOrderId.set(null);
    const request = ++this.detailRequest;
    this.order.set(row);
    this.tracking.set(null);
    this.transferOpen.set(false);
    this.transferOptions.set(null);
    this.detailError.set('');
    this.detailLoading.set(true);
    try {
      const result = await this.api.orderTracking(row.id);
      if (request === this.detailRequest) {
        this.tracking.set(result);
        this.order.set(result.order);
      }
    } catch (error) {
      if (request === this.detailRequest) this.detailError.set(errorMessage(error));
    } finally {
      if (request === this.detailRequest) this.detailLoading.set(false);
    }
  }

  close() {
    if (this.transferSaving()) return;
    this.detailRequest++;
    this.order.set(null);
  }

  async startTransfer(orderId: number) {
    const request = this.detailRequest;
    this.transferOpen.set(true);
    this.transferTarget = '';
    this.transferOptions.set(null);
    this.transferError.set('');
    this.transferLoading.set(true);
    try {
      const options = await this.api.transferOptions(orderId);
      if (request === this.detailRequest) this.transferOptions.set(options);
    } catch (error) {
      if (request === this.detailRequest) this.transferError.set(errorMessage(error));
    } finally {
      if (request === this.detailRequest) this.transferLoading.set(false);
    }
  }

  async submitTransfer(event: Event, orderId: number, target: string, reason: string, confirmed: boolean) {
    event.preventDefault();
    const options = this.transferOptions();
    if (!options || !target || this.transferSaving()) return;
    if (!reason.trim()) {
      this.transferError.set('اكتب سبب النقل.');
      return;
    }
    this.transferSaving.set(true);
    this.transferError.set('');
    try {
      await this.api.transferOrder({ orderId, toDeliveryId: Number(target),
        expectedDeliveryId: options.deliveryId, expectedStatus: options.deliveryStatus,
        reason: reason.trim(), handoffConfirmed: confirmed });
      this.transferredOrderId.set(orderId);
      const row = this.order();
      if (row) void this.open(row);
      void this.load(this.rows()?.pageIndex ?? 1);
    } catch (error) {
      this.transferError.set(errorMessage(error));
    } finally {
      this.transferSaving.set(false);
    }
  }
}
