import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { errorMessage, type Choice } from '../api';
import { AdminApi, type Account, type FinanceAccount } from '../admin/admin-api';
import { DateFieldComponent } from '../controls/date-field.component';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { orderStatuses, returnStatuses, returnTypes } from '../delivery-workflow';
import { LanguageService } from '../language.service';
import { MerchantApi, type BusinessReport, type BusinessReportFilters } from './merchant-api';

@Component({
  imports: [DatePipe, FormsModule, DateFieldComponent, SelectFieldComponent],
  templateUrl: './business-reports.component.html',
  styles: `
    .report-filters { display: grid; gap: 12px; padding: 16px; margin-block-end: 16px; }
    .report-actions, .report-summary { display: flex; flex-wrap: wrap; gap: 10px; align-items: center; }
    .report-summary { margin-block-start: 6px; }
    .report-summary span { display: inline-flex; gap: 6px; }
  `
})
export class BusinessReportsComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(MerchantApi);
  private readonly adminApi = inject(AdminApi);
  private readonly route = inject(ActivatedRoute);
  private readonly employee = this.route.snapshot.data['employeeView'] === true;
  readonly admin = this.route.snapshot.data['systemReports'] === true;
  readonly businesses = signal<Choice[]>([]);
  readonly merchants = signal<Account[]>([]);
  readonly couriers = signal<FinanceAccount[]>([]);
  readonly accountError = signal('');
  readonly businessError = signal('');
  readonly result = signal<BusinessReport | null>(null);
  readonly applied = signal<BusinessReportFilters | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly orderStatuses = orderStatuses;
  readonly returnStatuses = returnStatuses;
  readonly returnTypes = returnTypes;
  readonly reportKindOptions: SelectOption[] = [{ id: false, name: 'الطلبات' }, { id: true, name: 'المرتجعات' }];
  readonly merchantOptions = computed<SelectOption[]>(() => [{ id: null, name: 'كل التجار' },
    ...this.merchants().map(item => ({ id: item.id, name: item.name || item.username }))]);
  readonly courierOptions = computed<SelectOption[]>(() => [{ id: null, name: 'كل المندوبين والطلبات غير المسندة' },
    ...this.couriers().map(item => ({ id: item.id, name: item.name || item.username }))]);
  readonly businessOptions = computed<SelectOption[]>(() => [{ id: null, name: 'كل الأنشطة المتاحة' }, ...this.businesses()]);
  get statusOptions(): SelectOption[] {
    const labels = this.filters.isReturn ? returnStatuses : orderStatuses;
    return [{ id: null, name: 'كل الحالات' }, ...labels.map((name, id) => ({ id, name }))];
  }
  readonly filters: BusinessReportFilters;
  private request = 0;
  private businessRequest = 0;

  constructor() {
    const today = new Date();
    const month = today.getFullYear() + '-' + String(today.getMonth() + 1).padStart(2, '0');
    this.filters = { from: month + '-01', to: month + '-' + String(today.getDate()).padStart(2, '0'),
      businessId: null, isReturn: false, status: null };
    void this.loadBusinesses();
    if (this.admin) void this.loadAccounts();
    this.apply();
  }

  async loadBusinesses() {
    const request = ++this.businessRequest;
    this.businessError.set('');
    try {
      const choices = await (this.admin ? this.adminApi.businesses(this.filters.merchantId ?? undefined)
        : this.employee ? this.api.employeeOrderChoices() : this.api.businessChoices());
      if (request === this.businessRequest) this.businesses.set(choices);
    } catch (error) {
      if (request === this.businessRequest) this.businessError.set(errorMessage(error));
    }
  }

  changeMerchant(merchantId: number | null) {
    this.filters.merchantId = merchantId;
    this.filters.businessId = null;
    this.businesses.set([]);
    void this.loadBusinesses();
  }

  async loadAccounts() {
    this.accountError.set('');
    try {
      const [merchants, couriers] = await Promise.all([this.adminApi.merchants(), this.adminApi.settlementAccounts('courier')]);
      this.merchants.set(merchants);
      this.couriers.set(couriers);
    } catch (error) {
      this.accountError.set(errorMessage(error));
    }
  }

  apply() {
    const { from, to } = this.filters;
    if (!from || !to || from > to) {
      this.error.set('اختار فترة صحيحة. تاريخ البداية لازم يسبق تاريخ النهاية أو يساويه.');
      return;
    }
    this.applied.set({ ...this.filters });
    this.result.set(null);
    void this.load(1);
  }

  async load(page: number) {
    const criteria = this.applied();
    if (!criteria) return;
    const request = ++this.request;
    this.error.set('');
    this.loading.set(true);
    try {
      const result = await this.api.businessReport(criteria, page, this.admin);
      if (request === this.request) this.result.set(result);
    } catch (error) {
      if (request === this.request) this.error.set(errorMessage(error));
    } finally {
      if (request === this.request) this.loading.set(false);
    }
  }
}
