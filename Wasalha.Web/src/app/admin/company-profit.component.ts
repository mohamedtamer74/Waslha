import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { errorMessage } from '../api';
import { balanceDirections, type BalanceDirection } from '../balance-direction';
import { DateFieldComponent } from '../controls/date-field.component';
import { LanguageService } from '../language.service';
import { AdminApi, type CompanyProfit } from './admin-api';

@Component({
  imports: [DecimalPipe, FormsModule, DateFieldComponent],
  templateUrl: './company-profit.component.html',
  styles: `
    .profit-panel { padding: 16px; margin-block-end: 16px; }
    .profit-action { margin-block-start: 12px; }
    .profit-total { font-size: 1.45rem; font-weight: 700; }
    .profit-table { margin-block-start: 16px; }
  `
})
export class CompanyProfitComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(AdminApi);
  readonly report = signal<CompanyProfit | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly period = signal<{ from: string; to: string } | null>(null);
  from: string;
  to: string;

  constructor() {
    const today = new Date();
    const month = today.getFullYear() + '-' + String(today.getMonth() + 1).padStart(2, '0');
    this.from = month + '-01';
    this.to = month + '-' + String(today.getDate()).padStart(2, '0');
    void this.load();
  }

  resultLabel(direction: BalanceDirection) {
    return direction === balanceDirections.credit ? 'ربح' : direction === balanceDirections.debit ? 'خسارة' : 'تعادل';
  }

  async load() {
    if (this.loading()) return;
    const { from, to } = this;
    this.error.set('');
    if (!from || !to || from > to) {
      this.error.set('اختار تاريخ بداية ونهاية صحيحين.');
      return;
    }
    this.loading.set(true);
    try {
      this.report.set(await this.api.companyProfit(from, to));
      this.period.set({ from, to });
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.loading.set(false);
    }
  }
}
