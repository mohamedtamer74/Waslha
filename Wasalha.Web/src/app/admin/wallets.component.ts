import { DatePipe, DecimalPipe, NgTemplateOutlet } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { errorMessage } from '../api';
import { balanceDirections, balanceLabel, type BalanceDirection } from '../balance-direction';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { LanguageService } from '../language.service';
import { AdminDialogComponent } from './admin-dialog.component';
import { AdminApi, type Account, type CashCollection, type LedgerEntry, type Page, type WalletRow, type WalletTotals } from './admin-api';

type Action = 'Add' | 'Credit' | 'Debit';
type Details = 'ledger' | 'cash';

@Component({
  imports: [DatePipe, DecimalPipe, NgTemplateOutlet, FormsModule, AdminDialogComponent, SelectFieldComponent],
  templateUrl: './wallets.component.html',
  styles: `
    .wallet-summary { display: grid; grid-template-columns: repeat(auto-fit,minmax(160px,1fr)); gap: 10px; margin-block-end: 16px; }
    .wallet-summary div { padding: 14px; }
    .wallet-summary strong { display: block; margin-top: 2px; font-size: 1.15rem; }
    .wallet-actions { display: flex; flex-wrap: wrap; gap: 6px; }
    .wallet-form { display: grid; gap: 12px; }
  `
})
export class WalletsComponent {
  private readonly api = inject(AdminApi);
  readonly lang = inject(LanguageService);
  readonly wallets = signal<Page<WalletRow> | null>(null);
  readonly totals = signal<WalletTotals | null>(null);
  readonly totalsError = signal('');
  readonly loading = signal(false);
  readonly error = signal('');
  readonly success = signal('');
  readonly selected = signal<WalletRow | null>(null);
  readonly action = signal<Action | null>(null);
  readonly detail = signal<Details>('ledger');
  readonly ledger = signal<Page<LedgerEntry> | null>(null);
  readonly cash = signal<Page<CashCollection> | null>(null);
  readonly candidates = signal<Account[]>([]);
  readonly detailLoading = signal(false);
  readonly detailError = signal('');
  readonly editError = signal('');
  readonly saving = signal(false);
  search = '';
  amount: number | null = null;
  candidateId: number | null = null;
  note = '';
  openingDirection: BalanceDirection = balanceDirections.credit;
  readonly balanceDirections = balanceDirections;
  readonly directionOptions: SelectOption[] = [
    { id: balanceDirections.credit, name: 'دائن' },
    { id: balanceDirections.debit, name: 'مدين' }
  ];
  readonly balanceLabel = balanceLabel;
  readonly labels = { Add: 'فتح محفظة', Credit: 'إضافة رصيد', Debit: 'خصم رصيد' };
  readonly cashKinds = ['مستحقات توصيل', 'نقد محصّل', 'استرداد للعميل'];
  private request = 0;

  constructor() { void this.load(); void this.loadTotals(); }

  get candidateOptions() { return this.candidates().map(row => ({ id: row.id, name: row.name || row.username })); }

  async load(index = 1) {
    if (this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    try { this.wallets.set(await this.api.wallets(index, this.search.trim())); }
    catch (error) { this.error.set(errorMessage(error)); }
    finally { this.loading.set(false); }
  }

  async loadTotals() {
    this.totalsError.set('');
    try { this.totals.set(await this.api.walletTotals()); }
    catch (error) { this.totalsError.set(errorMessage(error)); }
  }

  open(row: WalletRow) {
    this.selected.set(row);
    this.action.set(null);
    this.ledger.set(null);
    this.cash.set(null);
    this.detail.set('ledger');
    void this.loadDetails(1);
  }

  async loadDetails(index: number, view = this.detail()) {
    const row = this.selected();
    if (!row) return;
    const request = ++this.request;
    this.detail.set(view);
    this.detailLoading.set(true);
    this.detailError.set('');
    try {
      if (view === 'ledger') {
        const page = await this.api.walletLedger(row.userId, index);
        if (request === this.request) this.ledger.set(page);
      } else {
        const page = await this.api.cashHistory(row.userId, index);
        if (request === this.request) this.cash.set(page);
      }
    } catch (error) { if (request === this.request) this.detailError.set(errorMessage(error)); }
    finally { if (request === this.request) this.detailLoading.set(false); }
  }

  begin(action: Action) {
    this.action.set(action);
    this.amount = action === 'Add' ? 0 : null;
    this.openingDirection = balanceDirections.credit;
    this.note = '';
    this.candidateId = null;
    this.editError.set('');
    if (action === 'Add') void this.lookup('');
  }

  async lookup(search: string) {
    const request = ++this.request;
    this.candidates.set([]);
    this.candidateId = null;
    this.editError.set('');
    this.detailLoading.set(true);
    try {
      const rows = await this.api.walletCandidates(search.trim());
      if (request === this.request) this.candidates.set(rows);
    } catch (error) { if (request === this.request) this.editError.set(errorMessage(error)); }
    finally { if (request === this.request) this.detailLoading.set(false); }
  }

  close() {
    this.request++;
    this.action.set(null);
    this.selected.set(null);
  }

  async save(action: Action) {
    const userId = action === 'Add' ? this.candidateId : this.selected()?.userId;
    if (!userId || this.saving()) return;
    if (action !== 'Add' && !this.note.trim()) return;
    const amount = this.amount;
    if (amount === null || !Number.isFinite(amount) || amount < (action === 'Add' ? 0 : 0.01)
      || !/^\d+(\.\d{1,2})?$/.test(String(amount))) {
      this.editError.set('أدخل مبلغًا صحيحًا بدقتين عشريتين بحد أقصى.');
      return;
    }

    this.saving.set(true);
    this.editError.set('');
    try {
      await this.api.saveWalletEntry(action, userId, amount, this.note.trim(),
        action === 'Add' ? this.openingDirection : undefined);
      this.success.set(action === 'Add' ? 'تم فتح المحفظة.' : 'تم تسجيل الحركة على المحفظة.');
      const current = this.selected();
      this.action.set(null);
      if (current) {
        try { this.selected.set(await this.api.wallet(current.id)); }
        catch (error) { this.close(); this.error.set(errorMessage(error)); }
        void this.loadDetails(1, 'ledger');
      }
      await Promise.all([this.load(this.wallets()?.pageIndex ?? 1), this.loadTotals()]);
    } catch (error) { this.editError.set(errorMessage(error)); }
    finally { this.saving.set(false); }
  }
}
