import { DatePipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { LucideAngularModule, MapPin, RefreshCw, Truck } from 'lucide-angular';
import { errorMessage } from '../api';
import { LanguageService } from '../language.service';
import { AdminApi, type DispatchCourier, type DispatchOrder, type Page } from './admin-api';
import { AdminDialogComponent } from './admin-dialog.component';

@Component({
  imports: [DatePipe, LucideAngularModule, AdminDialogComponent],
  templateUrl: './dispatch.component.html',
  styles: `
    .dispatch-couriers { list-style: none; margin: 12px 0; padding: 0; display: grid; gap: 8px; }
    .dispatch-couriers li { display: flex; gap: 8px 16px; align-items: center; justify-content: space-between;
      flex-wrap: wrap; border: 1px solid var(--line); border-radius: var(--radius-sm); padding: 9px 12px; }
    .dispatch-couriers label { display: inline-flex; gap: 8px; align-items: center; cursor: pointer; }
    .dispatch-couriers input { accent-color: var(--signal); }
  `
})
export class DispatchComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(AdminApi);
  readonly icons = { MapPin, RefreshCw, Truck };
  readonly orders = signal<Page<DispatchOrder> | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly success = signal('');
  readonly selectedOrder = signal<DispatchOrder | null>(null);
  readonly selectedCourier = signal<number | null>(null);
  readonly couriers = signal<DispatchCourier[]>([]);
  readonly loadingCouriers = signal(false);
  readonly courierError = signal('');
  readonly assignError = signal('');
  readonly assigning = signal(false);
  readonly returnMode = signal(false);
  private courierRequest = 0;

  constructor() { void this.load(); }

  selectMode(isReturn: boolean) {
    if (this.loading() || this.returnMode() === isReturn) return;
    this.returnMode.set(isReturn);
    this.success.set('');
    this.orders.set(null);
    void this.load();
  }

  async load(page = 1) {
    if (this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    try {
      const isReturn = this.returnMode();
      let result = await this.api.pendingDispatchOrders(page, isReturn);
      if (!result.data.length && page > 1)
        result = await this.api.pendingDispatchOrders(Math.max(1, Math.min(page - 1, result.pagesCount)), isReturn);
      this.orders.set(result);
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.loading.set(false);
    }
  }

  open(order: DispatchOrder) {
    this.success.set('');
    this.selectedOrder.set(order);
    this.selectedCourier.set(null);
    this.couriers.set([]);
    void this.loadCouriers(order);
  }

  close() {
    this.courierRequest++;
    this.selectedOrder.set(null);
    this.assignError.set('');
  }

  async loadCouriers(order: DispatchOrder) {
    const request = ++this.courierRequest;
    this.loadingCouriers.set(true);
    this.courierError.set('');
    this.assignError.set('');
    try {
      const couriers = await this.api.dispatchCouriers(order.id, this.returnMode());
      if (request !== this.courierRequest) return;
      this.couriers.set(couriers);
      if (!couriers.some(courier => courier.id === this.selectedCourier())) this.selectedCourier.set(null);
    } catch (error) {
      if (request === this.courierRequest) this.courierError.set(errorMessage(error));
    } finally {
      if (request === this.courierRequest) this.loadingCouriers.set(false);
    }
  }

  mapUrl(courier: DispatchCourier) {
    const { latitude, longitude } = courier;
    if (latitude === null || longitude === null || !Number.isFinite(latitude) || !Number.isFinite(longitude)
      || Math.abs(latitude) > 90 || Math.abs(longitude) > 180) return null;
    return 'https://www.openstreetmap.org/?mlat=' + latitude + '&mlon=' + longitude + '#map=16/' + latitude + '/' + longitude;
  }

  async assign() {
    const order = this.selectedOrder();
    const courier = this.couriers().find(candidate => candidate.id === this.selectedCourier());
    if (!order || !courier || this.assigning() || this.loadingCouriers() || this.courierError()) return;
    this.assigning.set(true);
    this.assignError.set('');
    try {
      await this.api.assignDispatchOrder(order.id, courier.id, this.returnMode());
      this.close();
      const target = this.lang.text(this.returnMode() ? 'المرتجع رقم ' : 'الطلب رقم ');
      this.success.set(this.lang.text('تم إسناد') + ' ' + target + order.id + ' ' + this.lang.text('إلى') + ' ' + courier.name + '.');
      await this.load(this.orders()?.pageIndex ?? 1);
    } catch (error) {
      this.assignError.set(errorMessage(error));
    } finally {
      this.assigning.set(false);
    }
  }
}
