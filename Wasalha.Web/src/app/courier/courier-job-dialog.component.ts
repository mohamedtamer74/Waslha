import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, input, output, signal } from '@angular/core';
import { AdminDialogComponent } from '../admin/admin-dialog.component';
import { errorMessage } from '../api';
import { deliveryActions as action, orderStatuses, paymentMethods, payers, returnStatuses, returnTypes, type ReturnOrder } from '../delivery-workflow';
import { LanguageService } from '../language.service';
import { CourierApi, type CourierOrderDetail } from './courier-api';

type Command = { action: number | 'cash'; label: string; message: string };

@Component({
  selector: 'wasalha-courier-job-dialog',
  imports: [AdminDialogComponent, DatePipe, DecimalPipe],
  templateUrl: './courier-job-dialog.component.html'
})
export class CourierJobDialogComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(CourierApi);
  readonly order = input.required<CourierOrderDetail | ReturnOrder>();
  readonly dismissed = output<void>();
  readonly saved = output<string>();
  readonly busy = signal(false);
  readonly error = signal('');
  readonly confirmation = signal<Command | null>(null);
  readonly detail = computed(() => { const order = this.order(); return 'cashDue' in order ? order : null; });
  readonly returnOrder = computed(() => { const order = this.order(); return 'orderId' in order ? order : null; });
  readonly paymentMethods = paymentMethods;
  readonly payers = payers;
  readonly returnTypes = returnTypes;
  readonly stateLabel = computed(() => {
    const statuses = this.returnOrder() ? returnStatuses : orderStatuses;
    return statuses[this.order().deliveryStatus] ?? '—';
  });
  readonly commands = computed<Command[]>(() => {
    const order = this.order();
    const isReturn = !!this.returnOrder();
    if (order.deliveryStatus === 1) return [
      { action: action.accept, label: 'قبول الإسناد', message: 'تم قبول الإسناد.' },
      { action: action.reject, label: 'رفض الإسناد', message: 'رجع الطلب لقائمة الإسناد عند الإدارة.' }
    ];
    if (order.deliveryStatus === 2) {
      if (isReturn) return [
        { action: action.delivered, label: 'تم الاستلام من العميل', message: 'تم تسجيل استلام المرتجع.' },
        { action: action.notReceived, label: 'تعذّر الاستلام', message: 'تم تسجيل تعذّر استلام المرتجع.' }
      ];
      return [
        { action: action.delivered, label: 'تم التوصيل', message: 'تم تسجيل توصيل الطلب.' },
        { action: action.notReceived, label: 'العميل لم يستلم', message: 'تم تسجيل تعذّر التسليم.' },
        { action: action.returned, label: 'رجع للتاجر', message: 'تم تسجيل رجوع الطلب للتاجر.' }
      ];
    }
    const hasCash = isReturn ? this.returnOrder()?.hasCustomerCash : (this.detail()?.cashDue ?? 0) > 0;
    return order.deliveryStatus === 3 && hasCash && !order.isDriverCashDelivered
      ? [{ action: 'cash', label: 'سجّل تسليم النقد للإدارة', message: 'تم تسجيل تسليم النقد. في انتظار تأكيد الإدارة.' }]
      : [];
  });

  async confirm(command: Command) {
    if (this.busy()) return;
    this.busy.set(true);
    this.error.set('');
    try {
      const order = this.order();
      const isReturn = !!this.returnOrder();
      if (command.action === 'cash') await this.api.confirmCash(order.id, isReturn);
      else await this.api.changeStatus(order.id, command.action, isReturn);
      this.saved.emit(command.message);
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}
