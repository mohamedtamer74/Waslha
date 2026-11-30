import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { errorMessage, type Choice } from '../api';
import { balanceLabel } from '../balance-direction';
import { DateFieldComponent } from '../controls/date-field.component';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { LanguageService } from '../language.service';
import { MerchantApi, type MerchantFinance, type MerchantFinanceEntry, type MerchantFinanceFilters,
  type MerchantFinanceView, type MerchantSale } from './merchant-api';

@Component({
  imports: [DatePipe, DecimalPipe, FormsModule, DateFieldComponent, SelectFieldComponent],
  templateUrl: './merchant-finance.component.html',
  styles: `
    .finance-block { padding: 16px; margin-block-end: 16px; }
    .finance-block .button { margin-block-start: 12px; }
    .wallet-amount { font-size: 1.35rem; font-weight: 700; }
  `
})
export class MerchantFinanceComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(MerchantApi);
  readonly filters: MerchantFinanceFilters;
  readonly applied = signal<MerchantFinanceFilters | null>(null);
  readonly data = signal<MerchantFinance | null>(null);
  readonly businesses = signal<Choice[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly businessError = signal('');
  readonly loadingBusinesses = signal(false);
  readonly balanceLabel = balanceLabel;
  readonly labels: Record<MerchantFinanceView, string> = {
    Ledger: 'حركات المحفظة', Settlements: 'التسويات', Sales: 'مبيعات الأنشطة'
  };
  readonly viewOptions: SelectOption[] = [
    { id: 'Ledger', name: 'حركات المحفظة' },
    { id: 'Settlements', name: 'التسويات' },
    { id: 'Sales', name: 'مبيعات الأنشطة' }
  ];
  readonly businessOptions = computed<SelectOption[]>(() => [{ id: null, name: 'كل الأنشطة' }, ...this.businesses()]);
  private request = 0;

  constructor() {
    const today = new Date();
    const month = today.getFullYear() + '-' + String(today.getMonth() + 1).padStart(2, '0');
    this.filters = { view: 'Ledger', businessId: null, from: month + '-01',
      to: month + '-' + String(today.getDate()).padStart(2, '0') };
    this.apply();
  }

  changeView(view: MerchantFinanceView) {
    this.filters.view = view;
    if (view === 'Sales' && !this.businesses().length) void this.loadBusinesses();
  }

  isSale(row: MerchantFinanceEntry | MerchantSale): row is MerchantSale {
    return 'ordersCount' in row;
  }

  async loadBusinesses() {
    if (this.loadingBusinesses()) return;
    this.loadingBusinesses.set(true);
    this.businessError.set('');
    try { this.businesses.set(await this.api.businessChoices()); }
    catch (error) { this.businessError.set(errorMessage(error)); }
    finally { this.loadingBusinesses.set(false); }
  }

  apply() {
    const { from, to } = this.filters;
    if (!from || !to || from > to) {
      this.error.set('اختار فترة صحيحة. تاريخ البداية لازم يسبق تاريخ النهاية أو يساويه.');
      return;
    }
    this.applied.set({ ...this.filters });
    this.data.set(null);
    void this.load(1);
  }

  async load(page: number) {
    const filters = this.applied();
    if (!filters) return;
    const request = ++this.request;
    this.loading.set(true);
    this.error.set('');
    try {
      const data = await this.api.finance(filters, page);
      if (request === this.request) this.data.set(data);
    } catch (error) {
      if (request === this.request) this.error.set(errorMessage(error));
    } finally {
      if (request === this.request) this.loading.set(false);
    }
  }
}
