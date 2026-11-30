import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { errorMessage } from '../api';
import { balanceDirections, balanceLabel } from '../balance-direction';
import { DateFieldComponent } from '../controls/date-field.component';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { LanguageService } from '../language.service';
import { AdminApi, type AccountingReport, type AccountingReportFilters, type FinanceAccount } from './admin-api';

@Component({
  imports: [DatePipe, DecimalPipe, FormsModule, DateFieldComponent, SelectFieldComponent],
  templateUrl: './accounting-reports.component.html',
  styles: `
    .report-filters { padding: 16px; margin-block-end: 16px; }
    .report-filters .button { margin-block-start: 12px; }
    .report-totals { display: flex; flex-wrap: wrap; gap: 12px; margin-block: 8px; }
  `
})
export class AccountingReportsComponent {
  private readonly api = inject(AdminApi);
  readonly lang = inject(LanguageService);
  private readonly couriers = signal<FinanceAccount[]>([]);
  private readonly merchants = signal<FinanceAccount[]>([]);
  readonly kind = signal(false);
  readonly role = signal<boolean | null>(null);
  readonly accounts = computed(() => {
    if (!this.kind() || this.role() === false) return this.couriers();
    if (this.role() === true) return this.merchants();
    return [...new Map([...this.couriers(), ...this.merchants()].map(account => [account.id, account])).values()];
  });
  readonly accountError = signal('');
  readonly error = signal('');
  readonly loading = signal(false);
  readonly report = signal<AccountingReport | null>(null);
  readonly applied = signal<AccountingReportFilters | null>(null);
  readonly cashLabels = ['مع المندوب', 'بانتظار تأكيد الاستلام', 'تم تأكيد الاستلام'];
  readonly settlementLabels = [balanceLabel(balanceDirections.balanced), balanceLabel(balanceDirections.credit),
    balanceLabel(balanceDirections.debit)];
  readonly kindOptions: SelectOption[] = [{ id: false, name: 'التحصيل النقدي' }, { id: true, name: 'التسويات' }];
  readonly roleOptions: SelectOption[] = [{ id: null, name: 'كل الحسابات' },
    { id: true, name: 'التجار' }, { id: false, name: 'المندوبون' }];
  readonly accountOptions = computed<SelectOption[]>(() => [
    { id: null, name: this.kind() ? 'كل الحسابات المتاحة' : 'كل المندوبين' },
    ...this.accounts().map(account => ({ id: account.id, name: account.name || account.username }))
  ]);
  readonly statusOptions = computed<SelectOption[]>(() => [
    { id: null, name: 'الكل' },
    ...(this.kind() ? this.settlementLabels : this.cashLabels).map((name, id) => ({ id, name }))
  ]);
  from: string;
  to: string;
  status: number | null = null;
  accountId: number | null = null;
  private request = 0;

  constructor() {
    const today = new Date();
    const month = today.getFullYear() + '-' + String(today.getMonth() + 1).padStart(2, '0');
    this.from = month + '-01';
    this.to = month + '-' + String(today.getDate()).padStart(2, '0');
    void this.loadAccounts();
    this.apply();
  }

  async loadAccounts() {
    this.accountError.set('');
    try {
      const [couriers, merchants] = await Promise.all([
        this.api.settlementAccounts('courier'), this.api.settlementAccounts('merchant')
      ]);
      this.couriers.set(couriers);
      this.merchants.set(merchants);
    } catch (error) {
      this.accountError.set(errorMessage(error));
    }
  }

  changeKind(value: boolean) {
    this.kind.set(value);
    this.role.set(null);
    this.status = null;
    this.accountId = null;
  }

  changeRole(value: boolean | null) {
    this.role.set(value);
    this.accountId = null;
  }

  apply() {
    if (!this.from || !this.to || this.from > this.to) {
      this.error.set('اختار تاريخ بداية ونهاية صحيحين.');
      return;
    }
    this.applied.set({ from: this.from, to: this.to, isSettlement: this.kind(), accountId: this.accountId,
      merchants: this.role(), status: this.status });
    this.report.set(null);
    void this.load(1);
  }

  async load(page: number) {
    const filters = this.applied();
    if (!filters) return;
    const request = ++this.request;
    this.error.set('');
    this.loading.set(true);
    try {
      const report = await this.api.accountingReport(filters, page);
      if (request === this.request) this.report.set(report);
    } catch (error) {
      if (request === this.request) this.error.set(errorMessage(error));
    } finally {
      if (request === this.request) this.loading.set(false);
    }
  }
}
