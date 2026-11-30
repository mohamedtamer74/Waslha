import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { Choice, WasalhaApi } from '../api';
import type { OrderTracking, TrackingOrder } from '../order-tracking.component';
import { overviewPath, type WorkspaceOverview, type AccountingOverview } from '../workspace/workspace-overview';

export type LocationKind = 'Governorates' | 'Cities' | 'Areas';
export interface Location extends Choice { cityId?: number; cityName?: string; deliveryPrice?: number }
export interface LocationInput { name: string; governorateId?: number; cityId?: number; deliveryPrice?: number }
export type Role = Choice;
export type AccountKind = 'Admin' | 'Accountant' | 'Merchant' | 'Employee' | 'Delivery';
export type ProfileKind = 'Merchant' | 'Employee' | 'Delivery';

export const accountKinds: ReadonlyArray<{ key: AccountKind; name: string; description: string }> = [
  { key: 'Admin', name: 'مدير النظام', description: 'إدارة الحسابات وإعدادات التشغيل.' },
  { key: 'Accountant', name: 'محاسب', description: 'متابعة المعاملات والحسابات المالية.' },
  { key: 'Merchant', name: 'تاجر', description: 'حساب تاجر وأنشطته التجارية.' },
  { key: 'Employee', name: 'موظف', description: 'موظف تابع لتاجر وأنشطته.' },
  { key: 'Delivery', name: 'مندوب توصيل', description: 'التوصيل في نطاق المناطق المسندة إليه.' }
];

export function roleName(key: string): string { return accountKinds.find(kind => kind.key === key)?.name ?? key; }

export interface Account {
  id: number; name?: string | null; username: string; email?: string | null;
  phoneNumber?: string | null; roles?: Role[];
  freeDeliveryRetries?: number; freeReturnRetries?: number; businessFieldIds?: number[];
  merchantId?: number | null; merchantName?: string | null;
  businessAssignments?: { businessId: number; businessName?: string | null }[];
  phone2?: string | null; latitude?: number | null; longitude?: number | null;
  deliveryEarningMethod?: number | null; deliveryEarningPerOrder?: number | null;
  vehicleBrand?: string | null; vehicleModel?: string | null; vehiclePlateNumber?: string | null;
  areaIds?: number[];
}
export interface Page<T> { data: T[]; itemsCount: number; pageIndex: number; pagesCount: number }
export interface DispatchOrder {
  id: number; businessName: string; areaName: string; customerName: string; scheduledDeliveryDate: string;
}
export interface DispatchCourier { id: number; name: string; latitude: number | null; longitude: number | null }
export interface CashHandover {
  id: number; orderId: number | null; returnOrderId: number | null; deliveryId: number; deliveryName: string;
  amountCollected: number; ready: boolean;
}
export interface CashHandoverPage extends Page<CashHandover> { pendingHandover: number; pendingConfirmation: number }
export interface FinanceAccount { id: number; name: string | null; username: string; walletBalance: number | null;
  walletDirection: import('../balance-direction').BalanceDirection | null }
export type SettlementAccountKind = 'courier' | 'merchant';
export interface CourierSettlement { id: number; fromDate: string; toDate: string; totalAmount: number;
  direction: import('../balance-direction').BalanceDirection; notes: string | null }
export interface SettlementPreview { count: number; total: number; direction: import('../balance-direction').BalanceDirection;
  breakdown: { kind: string; amount: number }[] }
export interface WalletRow { id: number; userId: number; userName: string; balance: number;
  balanceDirection: import('../balance-direction').BalanceDirection }
export interface WalletTotals { totalCredit: number; totalDebit: number }
export interface CompanyProfitBreakdown { fees: number; courierEarnings: number; net: number;
  direction: import('../balance-direction').BalanceDirection }
export interface CompanyProfit {
  totalCompanyProfit: number; profitDirection: import('../balance-direction').BalanceDirection;
  totalOrders: number; pickedUpReturns: number; customerRefunds: number;
  orders: CompanyProfitBreakdown; returns: CompanyProfitBreakdown;
}
export interface AccountingReportFilters {
  from: string; to: string; isSettlement: boolean; accountId: number | null;
  merchants: boolean | null; status: number | null;
}
export interface AccountingReport extends Page<{
  id: number; accountName: string; amount: number; status: number;
  recordedAt: string; orderId: number | null; returnId: number | null;
}> {
  totals: { status: number; amount: number; count: number }[];
}
export interface LedgerEntry { id: number; transactionDate: string; amount: number; type: number; note?: string; isSettled: boolean; isSettlementAdjustment: boolean }
export interface CashCollection { id: number; orderId?: number; returnOrderId?: number; amountCollected: number; kind: number; collectionDate: string; isSettled: boolean }
interface Envelope<T> { success: boolean; data: T; message?: string }

const userPath = '/api/Users/';
const all = { isPagingEnabled: false, sortColumn: 'Name', sortDirection: 'asc' };
const specialized = { Merchant: 'Merchants', Employee: 'Employees', Delivery: 'Deliveries' } as const;

@Injectable({ providedIn: 'root' })
export class AdminApi {
  private readonly http = inject(HttpClient);
  private readonly auth = inject(WasalhaApi);
  private readonly router = inject(Router);

  private async request<T>(method: string, url: string, body?: unknown, finance = false): Promise<T> {
    const token = await (finance ? this.auth.financeToken() : this.auth.adminToken());
    if (!token) {
      await this.router.navigateByUrl('/login');
      throw new Error('انتهت صلاحية جلسة الإدارة. سجّل الدخول مرة أخرى.');
    }
    try {
      return await firstValueFrom(this.http.request<T>(method, url, {
        body, headers: { Authorization: 'Bearer ' + token, 'Accept-Language': 'ar-EG' }
      }));
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401 && this.auth.session()?.token === token) {
        this.auth.clearSession();
        await this.router.navigateByUrl('/login');
      }
      throw error;
    }
  }

  private async unwrap<T>(method: string, url: string, body?: unknown, finance = false): Promise<T> {
    const result = await this.request<Envelope<T>>(method, url, body, finance);
    if (!result.success) throw new Error(result.message || 'تعذّر إكمال العملية.');
    return result.data;
  }

  async locations(kind: LocationKind, parent?: number): Promise<Location[]> {
    const action = kind === 'Cities' && parent ? 'GetAllCitiesByGovernorateId/' + parent
      : kind === 'Areas' && parent ? 'GetAllAreasByCityId/' + parent : 'GetAll';
    return (await this.request<Page<Location>>('POST', '/api/' + kind + '/' + action, all)).data;
  }

  saveLocation(kind: LocationKind, input: LocationInput, id?: number) {
    return this.unwrap<Location>(id === undefined ? 'POST' : 'PUT', '/api/' + kind + (id === undefined ? '/Add' : '/Update/' + id), input);
  }

  deleteLocation(kind: LocationKind, id: number) {
    return this.unwrap('DELETE', '/api/' + kind + '/Delete/' + id);
  }

  roles() { return this.unwrap<Role[]>('GET', '/api/Role/GetAllRoles/'); }
  overview(businessId: number | null) { return this.request<WorkspaceOverview>('GET', overviewPath(businessId)); }
  accountingOverview() { return this.request<AccountingOverview>('GET', '/api/workspace-overview/accounting', undefined, true); }
  profile() { return this.request<Account>('GET', userPath + 'GetUserInfo/'); }

  pendingDispatchOrders(pageIndex: number, isReturn = false) {
    const path = isReturn ? '/api/ReturnOrder/GetPendingDispatchReturns' : '/api/Orders/GetPendingDispatchOrders';
    return this.request<Page<DispatchOrder>>('POST', path, { pageIndex, pageSize: 10 });
  }

  trackingOrders(pageIndex: number, search: string, status: string) {
    const query = new URLSearchParams();
    if (search) query.set('search', search);
    if (status) query.set('status', status);
    return this.request<Page<TrackingOrder>>('POST', '/api/Orders/GetTrackingOrders?' + query, { pageIndex, pageSize: 10 });
  }

  orderTracking(orderId: number) {
    return this.request<OrderTracking>('GET', '/api/Orders/GetOrderTracking/' + orderId);
  }

  transferOptions(orderId: number) {
    return this.request<{ deliveryId: number; deliveryStatus: number; deliveryName: string;
      couriers: { id: number; name: string }[] }>('GET', '/api/TransferOrders/GetEligibleCouriers/' + orderId);
  }

  transferOrder(input: { orderId: number; toDeliveryId: number; expectedDeliveryId: number;
    expectedStatus: number; reason: string; handoffConfirmed: boolean }) {
    return this.unwrap<string>('POST', '/api/TransferOrders/Add', input);
  }

  dispatchCouriers(orderId: number, isReturn = false) {
    const action = isReturn ? 'GetReturnDispatchCouriers' : 'GetDispatchCouriers';
    return this.request<DispatchCourier[]>('GET', '/api/Orders/' + action + '/' + orderId);
  }

  assignDispatchOrder(orderId: number, deliveryId: number, isReturn = false) {
    return isReturn
      ? this.unwrap<string>('POST', '/api/ReturnOrder/AssignOrderToReturn', { orderReturnId: orderId, deliveryId })
      : this.unwrap<string>('POST', '/api/Orders/AssignOrderToDelivery', { orderId, deliveryId });
  }

  cashHandovers(pageIndex: number, ready: boolean | null, returns: boolean | null) {
    const query = new URLSearchParams();
    if (ready !== null) query.set('ready', String(ready));
    if (returns !== null) query.set('returns', String(returns));
    return this.request<CashHandoverPage>('POST', '/api/DeliveryCashCollections/GetPendingHandovers?' + query,
      { pageIndex, pageSize: 10 }, true);
  }

  confirmHandover(row: CashHandover) {
    const path = row.returnOrderId
      ? '/api/ReturnOrder/UpdateReturnOrderPaymentStatus?orderId=' + row.returnOrderId
      : '/api/Orders/UpdateOrderPaymentStatus?orderId=' + row.orderId;
    return this.unwrap<string>('POST', path, {}, true);
  }

  settlementAccounts(kind: SettlementAccountKind) {
    const filter = kind === 'courier' ? 'couriers' : 'merchants';
    return this.request<FinanceAccount[]>('GET', '/api/Wallet/GetFinanceAccounts?' + filter + '=true', undefined, true);
  }

  accountingReport(filters: AccountingReportFilters, page: number) {
    const query = new URLSearchParams({ from: filters.from, to: filters.to,
      isSettlement: String(filters.isSettlement), page: String(page) });
    if (filters.accountId !== null) query.set('accountId', String(filters.accountId));
    if (filters.merchants !== null && filters.isSettlement) query.set('merchants', String(filters.merchants));
    if (filters.status !== null) query.set('status', String(filters.status));
    return this.request<AccountingReport>('GET', '/api/accounting/reports?' + query, undefined, true);
  }

  companyProfit(from: string, to: string) {
    const query = new URLSearchParams({ from, to: to + 'T23:59:59.9999999' });
    return this.request<CompanyProfit>('POST', '/api/Reports/GetCompanyProfitReport?' + query, undefined, true);
  }

  settlements(userId: number, pageIndex: number) {
    return this.request<Page<CourierSettlement>>('POST', '/api/Settlements/GetAllSettlementsForUserId/' + userId,
      { pageIndex, pageSize: 10, sortColumn: 'Id', sortDirection: 'desc' }, true);
  }

  settlementPreview(input: { userId: number; fromDate: string; toDate: string }, wallet: boolean) {
    const query = this.settlementQuery(input);
    query.set('wallet', String(wallet));
    return this.unwrap<SettlementPreview>('GET', '/api/Settlements/GetSettlementPreview?' + query, undefined, true);
  }

  settleAccount(input: { userId: number; fromDate: string; toDate: string; notes: string }, wallet: boolean, preview: SettlementPreview) {
    const query = this.settlementQuery(input);
    query.set('notes', input.notes);
    query.set('expectedCount', String(preview.count));
    query.set('expectedTotal', String(preview.total));
    query.set('expectedDirection', String(preview.direction));
    const action = wallet ? 'AddWalletSettlement' : 'AddPerOrderSettlement';
    return this.unwrap<string>('POST', '/api/Settlements/' + action + '?' + query, {}, true);
  }

  wallets(pageIndex: number, search: string) {
    return this.financePage<WalletRow>('/api/Wallet/GetAll', pageIndex, search ? { userName: search } : undefined);
  }

  walletTotals() { return this.unwrap<WalletTotals>('POST', '/api/Wallet/GetWalletTotals', {}, true); }
  wallet(id: number) { return this.unwrap<WalletRow>('GET', '/api/Wallet/GetById/' + id, undefined, true); }
  walletCandidates(search: string) {
    return this.request<Account[]>('GET', '/api/Wallet/GetFinanceAccounts?' + new URLSearchParams({ search }), undefined, true);
  }
  walletLedger(userId: number, page: number) { return this.financePage<LedgerEntry>('/api/Transactions/GetAllTransactionForUserId/' + userId, page); }
  cashHistory(userId: number, page: number) { return this.financePage<CashCollection>('/api/DeliveryCashCollections/GetAllCollectionsForUserId/' + userId, page); }
  saveWalletEntry(action: 'Add' | 'Credit' | 'Debit', userId: number, amount: number, note: string,
    direction?: import('../balance-direction').BalanceDirection) {
    return this.unwrap<string>('POST', '/api/Wallet/' + action, { userId, amount, note, direction }, true);
  }

  private financePage<T>(path: string, pageIndex: number, readDto?: object) {
    return this.request<Page<T>>('POST', path, { pageIndex, pageSize: 10, sortColumn: 'Id', sortDirection: 'desc', readDto }, true);
  }

  private settlementQuery(input: { userId: number; fromDate: string; toDate: string }) {
    return new URLSearchParams({ userId: String(input.userId), fromDate: input.fromDate, toDate: input.toDate });
  }

  accounts(pageIndex: number, role: AccountKind | '', name: string) {
    const action = role && role in specialized ? 'GetAll' + specialized[role as keyof typeof specialized] : 'GetAllUsers';
    return this.request<Page<Account>>('POST', userPath + action, {
      pageIndex, pageSize: 10, sortColumn: 'Id', sortDirection: 'desc',
      ...(action === 'GetAllUsers' && role && { roleName: role }),
      ...(name && { readDto: { name, username: name } })
    });
  }

  async merchants() {
    return (await this.request<Page<Account>>('POST', userPath + 'GetAllMerchants', all)).data;
  }

  account(id: number, kind?: AccountKind) {
    const type = kind && kind in specialized ? kind : 'User';
    return this.unwrap<Account>('GET', userPath + 'Get' + type + 'ById/?id=' + id);
  }

  saveAccount(kind: AccountKind, model: FormData, edit: boolean) {
    const internal = kind === 'Admin' || kind === 'Accountant';
    const action = edit ? 'Edit' + (internal ? 'User' : kind)
      : internal ? 'CreateAdminOrAccountant/?roleName=' + kind : 'Create' + kind;
    // تُرسل الأرقام العشرية بالنقطة، وتظل رسائل الخادم بالعربية.
    const culture = kind === 'Delivery' ? '?culture=en-US&ui-culture=ar-EG' : '';
    return this.unwrap(edit ? 'PUT' : 'POST', userPath + action + culture, model);
  }

  deleteAccount(id: number) { return this.unwrap('DELETE', userPath + 'DeleteUser/?id=' + id); }
  setRoles(userId: number, roleIds: number[]) { return this.unwrap('POST', userPath + 'AddUserToRole/', { userId, roleIds }); }

  async businessFields() {
    return (await this.request<Page<Choice>>('POST', '/api/BusinessField/GetAll', all)).data;
  }

  async businesses(merchant?: number) {
    const path = merchant === undefined ? '/api/Business/GetAll' : '/api/Business/GetAllBusinessesByMerchantId?merchantId=' + merchant;
    return (await this.request<Page<Choice>>('POST', path, all)).data;
  }
}
