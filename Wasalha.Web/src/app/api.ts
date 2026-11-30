import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';

export interface Choice { id: number; name: string }
export interface Area extends Choice { deliveryPrice: number }
export interface Session { id: number; username: string; roles: string[]; token: string; expiresOn?: string }
interface LoginResult extends Session { isAuthenticated: boolean }
interface Envelope<T> { success: boolean; data: T; message?: string }
export interface OrderPayload {
  areaId: number; customerName: string; customerPhone: string;
  orderPrice: number; scheduledDeliveryDate: string;
  items: { itemType: string; quantity: number; sensitivity: number }[];
}
const sessionKey = 'wasalha.session';

const workspaces = { Admin: '/dashboard', Accountant: '/accounting', Delivery: '/courier', Merchant: '/merchant', Employee: '/employee' } as const;
type WebRole = keyof typeof workspaces;

function workspaceRole(roles?: readonly string[]): WebRole | null {
  if (roles?.includes('Admin')) return 'Admin';
  if (roles?.includes('Accountant')) return 'Accountant';
  if (roles?.includes('Delivery')) return 'Delivery';
  if (roles?.includes('Merchant')) return 'Merchant';
  return roles?.includes('Employee') ? 'Employee' : null;
}

export function errorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 401) return 'بيانات الدخول غير صحيحة، أو انتهت صلاحية الجلسة.';
    if (error.status === 403) return 'حسابك لا يملك صلاحية تنفيذ هذه العملية.';
    if (error.status === 429) return 'طلبات كتير في وقت قصير. حاول مرة أخرى خلال دقيقة.';
    const body = error.error;
    if (typeof body?.message === 'string' && body.message.trim()) return body.message;
    if (typeof body?.detail === 'string' && body.detail.trim()) return body.detail;
    if (!error.status || [502, 503, 504].includes(error.status)) return 'تعذّر الاتصال بخادم وصلها. حاول مرة أخرى.';
    if (error.status === 400) return 'راجع البيانات المدخلة وحاول مرة أخرى.';
    return 'تعذّر إكمال الطلب على خادم وصلها. حاول مرة أخرى.';
  }
  return error instanceof Error ? error.message : 'حصل خطأ. حاول مرة أخرى.';
}

function storedSession(): Session | null {
  try {
    const value: Session | null = JSON.parse(sessionStorage.getItem(sessionKey) ?? 'null');
    if (!value?.token || !Array.isArray(value.roles)) return null;
    return workspaceRole(value.roles) ? value : null;
  } catch { return null; }
}

@Injectable({ providedIn: 'root' })
export class WasalhaApi {
  private readonly http = inject(HttpClient);
  private refresh?: Promise<Session | null>;
  readonly session = signal<Session | null>(storedSession());

  async signIn(username: string, password: string): Promise<string> {
    const result = await firstValueFrom(this.http.post<Envelope<LoginResult>>(
      '/api/Authentication/token', { username, password }, { headers: { 'Accept-Language': 'ar-EG' } }));
    const data = result.data;
    if (!result.success || !data?.isAuthenticated || !data.token) throw new Error('تعذّر تسجيل الدخول.');
    const role = workspaceRole(data.roles);
    if (!role) throw new Error('حسابك صالح، ودوره معندوش واجهة متاحة هنا حاليًا.');
    this.saveSession(data, username);
    return workspaces[role];
  }

  private saveSession(data: Session, username: string): Session {
    const session = { id: data.id, username: data.username || username, roles: data.roles, token: data.token, expiresOn: data.expiresOn };
    try { sessionStorage.setItem(sessionKey, JSON.stringify(session)); } catch { /* الجلسة متاحة في الصفحة الحالية */ }
    this.session.set(session);
    return session;
  }

  adminToken(): Promise<string | null> { return this.tokenForRole('Admin'); }
  accountantToken(): Promise<string | null> { return this.tokenForRole('Accountant'); }
  async financeToken(): Promise<string | null> { return await this.adminToken() || await this.accountantToken(); }
  courierToken(): Promise<string | null> { return this.tokenForRole('Delivery'); }
  merchantToken(): Promise<string | null> { return this.tokenForRole('Merchant'); }
  employeeToken(): Promise<string | null> { return this.tokenForRole('Employee'); }
  async orderToken(): Promise<string | null> { return await this.merchantToken() || await this.employeeToken(); }

  async signedInWorkspace(): Promise<string | null> {
    const role = workspaceRole((await this.currentSession())?.roles);
    return role ? workspaces[role] : null;
  }

  private async tokenForRole(role: WebRole): Promise<string | null> {
    if (!this.session()?.roles.includes(role)) return null;
    const session = await this.currentSession();
    return session?.roles.includes(role) ? session.token : null;
  }

  private async currentSession(): Promise<Session | null> {
    const session = this.session();
    if (!session || !session.expiresOn || Date.parse(session.expiresOn) > Date.now()) return session;
    this.refresh ??= this.refreshSession(session).finally(() => { this.refresh = undefined; });
    return this.refresh;
  }

  private async refreshSession(previous: Session): Promise<Session | null> {
    try {
      const data = await firstValueFrom(this.http.get<LoginResult>('/api/Authentication/RefreshToken'));
      if (this.session() !== previous) return null;
      if (data.isAuthenticated && data.id === previous.id && data.token && workspaceRole(data.roles))
        return this.saveSession(data, previous.username);
    } catch { /* تسجيل الدخول مطلوب بعد انتهاء الجلسة */ }
    if (this.session() === previous) this.clearSession();
    return null;
  }

  async signOut(): Promise<void> {
    this.clearSession();
    await this.refresh;
    try {
      await firstValueFrom(this.http.post('/api/Authentication/RevokeToken', {}));
    } catch { /* الخروج من المتصفح تم، حتى لو انتهت صلاحية الجلسة على الخادم */ }
  }

  signOutCourier(): Promise<void> { return this.signOut(); }

  clearCourierSession(): void {
    if (this.session()?.roles.includes('Delivery')) this.clearSession();
  }

  clearSession(): void {
    this.session.set(null);
    try { sessionStorage.removeItem(sessionKey); } catch { /* التخزين غير متاح */ }
  }

  private async list<T extends Choice>(path: string): Promise<T[]> {
    const entries = await firstValueFrom(this.http.get<T[]>(path));
    return entries.filter(item => item.id > 0 && !!item.name);
  }

  governorates() { return this.list<Choice>('/api/public/orders/governorates'); }
  cities(governorate: number) { return this.list<Choice>('/api/public/orders/cities/' + governorate); }
  areas(city: number) { return this.list<Area>('/api/public/orders/areas/' + city); }

  async paymentMethods(): Promise<Choice[]> {
    const values = await firstValueFrom(this.http.get<{ value: number; nameAr: string }[]>('/api/Enums/GetPaymentMethod'));
    return values.map(value => ({ id: value.value, name: value.nameAr }));
  }

  async createOrder(payload: OrderPayload): Promise<string> {
    const result = await firstValueFrom(this.http.post<{ id: number }>('/api/public/orders', payload));
    return 'تم استلام طلبك للمراجعة. رقم الطلب ' + result.id + '.';
  }
}
