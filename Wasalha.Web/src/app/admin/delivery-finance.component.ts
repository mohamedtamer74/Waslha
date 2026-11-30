import { DatePipe, DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { HttpErrorResponse } from '@angular/common/http';
import { AdminDialogComponent } from './admin-dialog.component';
import { AdminApi, type CashHandover, type CashHandoverPage, type CourierSettlement, type FinanceAccount,
  type Page, type SettlementAccountKind, type SettlementPreview } from './admin-api';
import { errorMessage } from '../api';
import { balanceDirections, balanceLabel } from '../balance-direction';
import { DateFieldComponent } from '../controls/date-field.component';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { LanguageService } from '../language.service';

type SettlementInput = { userId: number; fromDate: string; toDate: string; notes: string };
type PreparedSettlement = { input: SettlementInput; wallet: boolean; preview: SettlementPreview; name: string };

@Component({
  imports: [DatePipe, DecimalPipe, FormsModule, AdminDialogComponent, DateFieldComponent, SelectFieldComponent],
  templateUrl: './delivery-finance.component.html',
  styles: `
    .finance-tabs { display: flex; flex-wrap: wrap; gap: 8px; margin-block-end: 14px; }
    .finance-panel { padding: 16px; margin-block-end: 14px; }
    .finance-account-field { display: grid; gap: 6px; }
    .finance-preview { display: flex; flex-wrap: wrap; align-items: center; gap: 10px; margin-block-start: 12px; }
  `
})
export class DeliveryFinanceComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(AdminApi);
  readonly view = signal<'cash' | 'settlements'>('cash');
  readonly handovers = signal<CashHandoverPage | null>(null);
  readonly history = signal<Page<CourierSettlement> | null>(null);
  readonly accounts = signal<FinanceAccount[]>([]);
  readonly selected = signal<CashHandover | null>(null);
  readonly prepared = signal<PreparedSettlement | null>(null);
  readonly loading = signal(false);
  readonly historyLoading = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly historyError = signal('');
  readonly dialogError = signal('');
  readonly success = signal('');
  userId: number | null = null;
  fromDate = '';
  toDate = '';
  notes = '';
  wallet = false;
  accountKind: SettlementAccountKind = 'courier';
  cashReady: boolean | null = null;
  cashReturns: boolean | null = null;
  readonly breakdownLabels: Record<string, string> = {
    orderEarning: 'عمولات الطلبات',
    returnEarning: 'عمولات المرتجعات',
    refundReimbursement: 'ردّ مبالغ دفعها المندوب للعملاء',
    walletCredit: 'إضافات المحفظة',
    walletDebit: 'خصومات المحفظة'
  };
  readonly balanceLabel = balanceLabel;
  readonly balanceDirections = balanceDirections;
  readonly cashReturnsOptions: SelectOption[] = [{ id: null, name: 'الطلبات والمرتجعات' },
    { id: false, name: 'الطلبات' }, { id: true, name: 'المرتجعات' }];
  readonly cashReadyOptions: SelectOption[] = [{ id: null, name: 'كل الحالات' },
    { id: false, name: 'لسه مع المندوب' }, { id: true, name: 'جاهز للتأكيد' }];
  readonly accountOptions = computed<SelectOption[]>(() => [{ id: null, name: 'اختر الحساب' },
    ...this.accounts().map(item => ({ id: item.id, name: item.name || item.username }))]);
  readonly walletOptions: SelectOption[] = [{ id: false, name: 'مستحقات التوصيل والمرتجعات' },
    { id: true, name: 'حركات المحفظة' }];
  private historyRequest = 0;

  constructor() { void this.loadCash(); }

  changeView(view: 'cash' | 'settlements') {
    if (this.view() === view || this.loading() || this.busy()) return;
    this.view.set(view);
    this.success.set('');
    this.error.set('');
    if (view === 'cash') void this.loadCash();
    else void this.loadAccounts();
  }

  async loadCash(index = 1) {
    this.loading.set(true);
    this.error.set('');
    try {
      let result = await this.api.cashHandovers(index, this.cashReady, this.cashReturns);
      if (!result.data.length && index > 1)
        result = await this.api.cashHandovers(Math.max(1, result.pagesCount), this.cashReady, this.cashReturns);
      this.handovers.set(result);
    } catch (error) { this.error.set(errorMessage(error)); }
    finally { this.loading.set(false); }
  }

  changeAccountKind(kind: SettlementAccountKind) {
    if (this.accountKind === kind) return;
    this.accountKind = kind;
    this.accounts.set([]);
    this.wallet = kind === 'merchant';
    this.success.set('');
    this.chooseAccount(null);
    void this.loadAccounts();
  }

  async loadAccounts() {
    this.loading.set(true);
    this.error.set('');
    try { this.accounts.set(await this.api.settlementAccounts(this.accountKind)); }
    catch (error) { this.error.set(errorMessage(error)); }
    finally { this.loading.set(false); }
  }

  chooseAccount(id: number | null) {
    this.userId = id;
    this.historyRequest++;
    this.history.set(null);
    this.historyError.set('');
    this.historyLoading.set(false);
    if (id) void this.loadHistory(1);
  }

  get account() { return this.accounts().find(account => account.id === this.userId); }

  async loadHistory(index: number) {
    if (!this.userId) return;
    const request = ++this.historyRequest;
    this.historyLoading.set(true);
    this.historyError.set('');
    try {
      const rows = await this.api.settlements(this.userId, index);
      if (request === this.historyRequest) this.history.set(rows);
    } catch (error) { if (request === this.historyRequest) this.historyError.set(errorMessage(error)); }
    finally { if (request === this.historyRequest) this.historyLoading.set(false); }
  }

  async preview() {
    const account = this.account;
    if (this.busy() || !account) return;
    this.error.set('');
    if (!this.fromDate || !this.toDate || this.fromDate > this.toDate) {
      this.error.set('اختار تاريخ بداية ونهاية صحيحين.');
      return;
    }
    const input = { userId: account.id, fromDate: this.fromDate, toDate: this.toDate, notes: this.notes.trim() };
    const wallet = this.accountKind === 'merchant' || this.wallet;
    this.busy.set(true);
    try {
      const preview = await this.api.settlementPreview(input, wallet);
      this.dialogError.set('');
      this.prepared.set({ input, wallet, preview, name: account.name || account.username });
    } catch (error) { this.error.set(errorMessage(error)); }
    finally { this.busy.set(false); }
  }

  async settle(entry: PreparedSettlement) {
    if (this.busy() || entry.preview.count === 0) return;
    this.busy.set(true);
    this.dialogError.set('');
    try {
      await this.api.settleAccount(entry.input, entry.wallet, entry.preview);
      this.prepared.set(null);
      this.success.set('تم حفظ التسوية.');
      await Promise.all([this.loadHistory(1), this.loadAccounts()]);
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 409) {
        this.prepared.set(null);
        this.error.set(errorMessage(error));
      } else this.dialogError.set(errorMessage(error));
    } finally { this.busy.set(false); }
  }

  openHandover(row: CashHandover) {
    this.dialogError.set('');
    this.selected.set(row);
  }

  async confirmCash(row: CashHandover) {
    if (this.busy() || !row.ready) return;
    this.busy.set(true);
    this.dialogError.set('');
    try {
      await this.api.confirmHandover(row);
      this.selected.set(null);
      this.success.set('تم تأكيد استلام النقد وتسجيل تسويته.');
      await this.loadCash(this.handovers()?.pageIndex ?? 1);
    } catch (error) { this.dialogError.set(errorMessage(error)); }
    finally { this.busy.set(false); }
  }
}
