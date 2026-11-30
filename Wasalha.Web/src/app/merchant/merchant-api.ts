import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { WasalhaApi, type Choice, type OrderPayload } from '../api';
import { LanguageService } from '../language.service';
import type { Account, Page } from '../admin/admin-api';
import type { ReturnOrder } from '../delivery-workflow';
import type { OrderTracking } from '../order-tracking.component';
import type { BalanceDirection } from '../balance-direction';
import { overviewPath, type WorkspaceOverview } from '../workspace/workspace-overview';

export interface BusinessInput {
  name: string;
  businessFieldId: number;
  merchantId: number;
  governorateId: number;
  cityId: number | null;
  areaId: number | null;
  latitude: number | null;
  longitude: number | null;
  mediaLinks: string[];
}

export interface Business extends Omit<BusinessInput, 'mediaLinks'> {
  id: number;
  mediaLinks: string[] | null;
  businessFieldName: string | null;
  merchantName: string | null;
  governorateName: string | null;
  cityName: string | null;
  areaName: string | null;
  employeeBusinesses?: { userId: number; name: string }[];
}

export interface MerchantOrder {
  id: number; businessName: string; areaName: string; customerName: string; deliveryStatus: number; orderPrice: number;
  items: { id: number; itemType: string; quantity: number; sensitivity: number }[];
}

export interface ReturnOrderInput {
  orderId: number; returnStatus: number; payer: number; paymentMethod: number; reason: string;
  refundAmount: number; exchangeAmount: number;
  returnItems: { itemType: string; quantityReturned: number; sensitivity: number }[];
  exchangeItems: { itemType: string; quantity: number; sensitivity: number }[];
}

export type MerchantFinanceView = 'Ledger' | 'Settlements' | 'Sales';
export interface MerchantFinanceFilters { from: string; to: string; view: MerchantFinanceView; businessId: number | null }
export interface MerchantFinanceEntry {
  id: number; amount: number; direction: BalanceDirection; recordedAt: string; note: string | null;
  fromDate: string | null; toDate: string | null; isSettled: boolean; isSettlementAdjustment: boolean;
}
export interface MerchantSale { id: number; name: string; amount: number; ordersCount: number }
export interface MerchantFinance extends Page<MerchantFinanceEntry | MerchantSale> {
  wallet: { balance: number; balanceDirection: BalanceDirection } | null;
}

export interface BusinessReportFilters {
  from: string; to: string; businessId: number | null; isReturn: boolean; status: number | null;
  merchantId?: number | null; courierId?: number | null;
}

export interface BusinessReport extends Page<{
  id: number; orderId: number; businessName: string; customerName: string; status: number;
  createdAt: string; returnType: number | null;
  merchantName: string | null; courierName: string | null;
}> {
  statusCounts: { status: number; count: number }[];
}

interface ResponseEnvelope<T> {
  success: boolean;
  data: T;
  message?: string;
}

const businessPath = '/api/Business/';
const fieldPath = '/api/BusinessField/';
const userPath = '/api/Users/';

@Injectable({ providedIn: 'root' })
export class MerchantApi {
  private readonly lang = inject(LanguageService);
  private readonly http = inject(HttpClient);
  private readonly auth = inject(WasalhaApi);
  private readonly router = inject(Router);

  businesses(pageIndex: number, name: string, admin = false) {
    const merchantId = this.auth.session()?.id ?? 0;
    const action = admin ? 'GetAll' : 'GetAllBusinessesByMerchantId?merchantId=' + merchantId;
    return this.request<Page<Business>>('POST', businessPath + action, this.pageOptions(pageIndex, name), admin);
  }

  business(id: number, admin = false) {
    return this.unwrap<Business>('GET', businessPath + 'GetById/' + id, undefined, admin);
  }

  saveBusiness(input: BusinessInput, id?: number, admin = false) {
    return id === undefined
      ? this.unwrap<Business>('POST', businessPath + 'Add', input, admin)
      : this.unwrap<Business>('PUT', businessPath + 'Update/' + id, input, admin);
  }

  deleteBusiness(id: number, admin = false) {
    return this.unwrap<string>('DELETE', businessPath + 'Delete/' + id, undefined, admin);
  }

  employees(pageIndex: number, name: string) {
    const session = this.auth.session();
    const readDto = session?.roles.includes('Admin')
      ? { merchantId: session.id }
      : name ? { name, username: name } : undefined;
    return this.request<Page<Account>>('POST', userPath + 'GetAllEmployees', {
      ...this.pageOptions(pageIndex, ''), readDto
    });
  }

  async employee(id: number) {
    const employee = await this.unwrap<Account>('GET', userPath + 'GetEmployeeById/?id=' + id);
    if (employee.merchantId !== this.auth.session()?.id)
      throw new Error(this.lang.text('الموظف ده غير تابع لحسابك.'));
    return employee;
  }

  saveEmployee(fields: FormData, edit: boolean) {
    return this.unwrap<string>(edit ? 'PUT' : 'POST',
      userPath + (edit ? 'EditEmployee/' : 'CreateEmployee/'), fields);
  }

  createOrder(payload: OrderPayload & { businessId: number; paymentMethod: number }) {
    return this.unwrap<unknown>('POST', '/api/Orders/Add', payload, 'order');
  }

  overview(businessId: number | null) {
    return this.request<WorkspaceOverview>('GET', overviewPath(businessId), undefined, 'order');
  }

  async employeeOrderChoices() {
    const page = await this.request<Page<Choice>>('POST', businessPath + 'GetAll',
      { isPagingEnabled: false, sortColumn: 'Name', sortDirection: 'asc' }, 'order');
    return page.data;
  }

  orders(pageIndex: number, businessId?: number) {
    const query = businessId ? '?businessId=' + businessId : '';
    return this.request<Page<MerchantOrder>>('POST', '/api/Orders/GetAllOrdersByMerchantId' + query,
      this.pageOptions(pageIndex, ''), 'order');
  }

  businessReport(filters: BusinessReportFilters, page: number, admin = false) {
    const query = new URLSearchParams({ from: filters.from, to: filters.to,
      isReturn: String(filters.isReturn), page: String(page) });
    if (filters.businessId !== null) query.set('businessId', String(filters.businessId));
    if (filters.status !== null) query.set('status', String(filters.status));
    if (admin && filters.merchantId != null) query.set('merchantId', String(filters.merchantId));
    if (admin && filters.courierId != null) query.set('courierId', String(filters.courierId));
    return this.request<BusinessReport>('GET', '/api/business-reports?' + query, undefined, admin ? true : 'order');
  }

  finance(filters: MerchantFinanceFilters, page: number) {
    const query = new URLSearchParams({ from: filters.from, to: filters.to, view: filters.view, page: String(page) });
    if (filters.view === 'Sales' && filters.businessId !== null) query.set('businessId', String(filters.businessId));
    return this.request<MerchantFinance>('GET', '/api/merchant/finance?' + query);
  }

  order(id: number) {
    return this.unwrap<MerchantOrder>('GET', '/api/Orders/GetById/' + id, undefined, 'order');
  }

  businessReturns(pageIndex: number, businessId?: number, status?: number) {
    const query = new URLSearchParams();
    if (businessId) query.set('businessId', String(businessId));
    if (status !== undefined) query.set('status', String(status));
    return this.request<Page<ReturnOrder>>('POST', '/api/ReturnOrder/GetBusinessReturns?' + query,
      this.pageOptions(pageIndex, ''), 'order');
  }

  orderTracking(orderId: number) {
    return this.request<OrderTracking>('GET', '/api/Orders/GetOrderTracking/' + orderId, undefined, 'order');
  }

  async orderReturns(orderId: number) {
    const page = await this.request<Page<ReturnOrder>>('POST',
      '/api/ReturnOrder/GetAllReturnOrdersByOrderId?orderId=' + orderId, { isPagingEnabled: false }, 'order');
    return page.data;
  }

  retryOrder(id: number, payer: number, failureReason: string, isReturn = false) {
    return isReturn
      ? this.unwrap('POST', '/api/ReturnOrderAttempt/Add', { returnOrderId: id, payer, failureReason })
      : this.unwrap('POST', '/api/DeliveryAttempts/Add', { orderId: id, payer, failureReason });
  }

  createReturn(input: ReturnOrderInput) { return this.unwrap('POST', '/api/ReturnOrder/Add', input); }

  async deliveryLocations<T extends Choice>(path: 'Governorates/GetAll' | `Cities/GetAllCitiesByGovernorateId/${number}` | `Areas/GetAllAreasByCityId/${number}`) {
    const page = await this.request<Page<T>>('POST', '/api/' + path,
      { isPagingEnabled: false, sortColumn: 'Name', sortDirection: 'asc' }, 'order');
    return page.data;
  }

  async businessChoices() {
    const merchantId = this.auth.session()?.id ?? 0;
    const page = await this.request<Page<Choice>>('POST',
      businessPath + 'GetAllBusinessesByMerchantId?merchantId=' + merchantId,
      { isPagingEnabled: false, sortColumn: 'Name', sortDirection: 'asc' });
    return page.data;
  }

  fieldPage(pageIndex: number, name: string, admin: boolean) {
    return this.request<Page<Choice>>('POST', fieldPath + 'GetAll', this.pageOptions(pageIndex, name), admin);
  }

  async fieldChoices() {
    const page = await this.request<Page<Choice>>('POST', fieldPath + 'GetAll',
      { isPagingEnabled: false, sortColumn: 'Name', sortDirection: 'asc' });
    return page.data;
  }

  saveField(name: string, id?: number) {
    return id === undefined
      ? this.unwrap<Choice>('POST', fieldPath + 'Add', { name }, true)
      : this.unwrap<Choice>('PUT', fieldPath + 'Update/' + id, { name }, true);
  }

  deleteField(id: number) {
    return this.unwrap<string>('DELETE', fieldPath + 'Delete/' + id, undefined, true);
  }

  private pageOptions(pageIndex: number, name: string) {
    return {
      pageIndex, pageSize: 10, sortColumn: 'Id', sortDirection: 'desc',
      ...(name && { readDto: { name } })
    };
  }

  private async unwrap<T>(method: string, url: string, body?: unknown, admin: boolean | 'order' = false): Promise<T> {
    const response = await this.request<ResponseEnvelope<T>>(method, url, body, admin);
    if (!response.success) throw new Error(this.lang.text(response.message || 'تعذّر إكمال العملية.'));
    return response.data;
  }

  private async request<T>(method: string, url: string, body?: unknown, admin: boolean | 'order' = false): Promise<T> {
    const token = await (admin === 'order' ? this.auth.orderToken() : admin ? this.auth.adminToken() : this.auth.merchantToken());
    if (!token) {
      await this.router.navigateByUrl('/login');
      throw new Error(this.lang.text('انتهت صلاحية الجلسة. سجّل دخولك مرة أخرى.'));
    }
    try {
      return await firstValueFrom(this.http.request<T>(method, url,
        { body, headers: { Authorization: 'Bearer ' + token, 'Accept-Language': 'ar-EG' } }));
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401 && this.auth.session()?.token === token) {
        this.auth.clearSession();
        await this.router.navigateByUrl('/login');
      }
      throw error;
    }
  }
}
