import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom, timeout, TimeoutError } from 'rxjs';
import { WasalhaApi } from '../api';
import { LanguageService } from '../language.service';
import type { Page } from '../admin/admin-api';
import type { ReturnOrder } from '../delivery-workflow';
import type { BalanceDirection } from '../balance-direction';
import type { CourierOverview } from '../workspace/workspace-overview';

export interface Position {
  latitude: number;
  longitude: number;
}

export interface SavedCourierLocation {
  latitude: number | null;
  longitude: number | null;
}

export interface CourierOrder {
  id: number;
  businessName: string;
  customerName: string;
  customerPhone: string;
  areaName: string;
  scheduledDeliveryDate: string;
  createDate: string;
  deliveryStatus: number;
}

export interface CourierOrderFilters {
  current?: boolean;
  previous?: boolean;
  status?: string;
  from?: string;
  to?: string;
}

export interface CourierFinance {
  earned: number;
  postedEarnings: number;
  pendingEarnings: number;
  settledToCourier: number;
  walletBalance: number | null;
  walletDirection: BalanceDirection | null;
  cashToHandOver: number;
  cashCollected: number;
  cashConfirmed: number;
  cashAwaitingConfirmation: number;
  pendingRefundReimbursement: number;
}

export type CourierPeriod = { from: string; to: string };

export interface CourierOrderDetail extends CourierOrder {
  paymentMethod: number; orderPrice: number; deliveryPrice: number; cashDue: number; isDriverCashDelivered: boolean;
}

export interface CourierState {
  available: boolean;
  latitude?: number | null;
  longitude?: number | null;
  locationUpdatedAt?: string | null;
}

export interface DispatchOffer {
  id: number;
  orderId: number;
  expiresAt: string;
  areaName: string;
}

export interface CourierJob {
  orderId: number;
  areaName: string;
  customerName: string;
  customerPhone: string;
  deliveryAddress?: string | null;
  cashAmount?: number | null;
  pickupLatitude: number | null;
  pickupLongitude: number | null;
  deliveryLatitude: number | null;
  deliveryLongitude: number | null;
}

@Injectable({ providedIn: 'root' })
export class CourierApi {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(WasalhaApi);
  private readonly router = inject(Router);
  private readonly lang = inject(LanguageService);

  savedLocation() { return this.request<SavedCourierLocation>('GET', '/location'); }
  overview() { return this.request<CourierOverview>('GET', '/courier', undefined, '/api/workspace-overview'); }
  updateLocation(position: Position) { return this.request<void>('PUT', '/location', position); }
  finance(period?: CourierPeriod) {
    return this.request<CourierFinance>('GET', '/finance' + (period ? '?' + new URLSearchParams(period) : ''));
  }

  orders(pageIndex: number, filters: CourierOrderFilters) {
    const query = new URLSearchParams();
    if (filters.current) query.set('current', 'true');
    if (filters.previous) query.set('previous', 'true');
    if (filters.status) query.set('status', filters.status);
    if (filters.from) query.set('from', filters.from);
    if (filters.to) query.set('to', filters.to);
    return this.request<Page<CourierOrder>>('POST', '/GetAssignedOrders?' + query,
      { pageIndex, pageSize: 10, sortColumn: 'Id', sortDirection: 'desc' }, '/api/Orders');
  }

  order(id: number) { return this.request<CourierOrderDetail>('GET', '/GetCourierOrder/' + id, undefined, '/api/Orders'); }

  returns(pageIndex: number, view: 'all' | 'current' | 'previous', status: string, period?: CourierPeriod) {
    const query = new URLSearchParams(period);
    if (view !== 'all') query.set('current', String(view === 'current'));
    if (status) query.set('status', status);
    return this.request<Page<ReturnOrder>>('POST', '/GetCourierReturns?' + query, { pageIndex, pageSize: 10 }, '/api/ReturnOrder');
  }

  changeStatus(id: number, action: number, isReturn = false) {
    return isReturn
      ? this.request('POST', '/UpdateReturnOrderStatus?returnOrderId=' + id + '&action=' + action, {}, '/api/ReturnOrder')
      : this.request('POST', '/UpdateOrderStatus?orderId=' + id + '&action=' + action, {}, '/api/Orders');
  }

  confirmCash(id: number, isReturn = false) {
    return isReturn
      ? this.request('POST', '/ConfirmDriverCashDeliveryForReturn?orderId=' + id, {}, '/api/ReturnOrder')
      : this.request('POST', '/ConfirmDriverCashDelivery?orderId=' + id, {}, '/api/Orders');
  }

  state() { return this.request<CourierState>('GET', '/dispatch/state'); }
  offer() { return this.request<DispatchOffer | null>('GET', '/dispatch/offer'); }
  job() { return this.request<CourierJob | null>('GET', '/dispatch/job'); }
  availability(available: boolean) { return this.request<void>('PUT', '/dispatch/availability', { available }); }
  position(position: Position) { return this.request<void>('PUT', '/dispatch/position', position); }
  answer(id: number, accepted: boolean) {
    return this.request<void>('POST', '/dispatch/offer/' + id + (accepted ? '/accept' : '/decline'), {});
  }
  complete(orderId: number) { return this.request<void>('POST', '/dispatch/job/' + orderId + '/complete', {}); }

  private async request<T>(method: string, path: string, body?: unknown, base = '/api/courier'): Promise<T> {
    const token = await this.auth.courierToken();
    if (!token) {
      void this.router.navigateByUrl('/login', { replaceUrl: true });
      throw new Error(this.lang.text('سجّل الدخول بحساب المندوب مرة أخرى.'));
    }
    try {
      return await firstValueFrom(this.http.request<T>(method, base + path, {
        body,
        headers: { Authorization: 'Bearer ' + token, 'Accept-Language': 'ar-EG' }
      }).pipe(timeout({ first: 12000 })));
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401 && this.auth.session()?.token === token) {
        this.auth.clearCourierSession();
        void this.router.navigateByUrl('/login', { replaceUrl: true });
      }
      if (error instanceof TimeoutError) throw new Error(this.lang.text('الخادم اتأخر في الرد. حاول مرة أخرى.'));
      throw error;
    }
  }
}
