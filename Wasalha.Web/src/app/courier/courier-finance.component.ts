import { DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { errorMessage } from '../api';
import { balanceLabel } from '../balance-direction';
import { LanguageService } from '../language.service';
import { CourierApi, type CourierFinance, type CourierPeriod } from './courier-api';
import { CourierPeriodComponent } from './courier-period.component';

@Component({
  imports: [DecimalPipe, CourierPeriodComponent],
  templateUrl: './courier-finance.component.html',
  styles: `
    .finance-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 13rem), 1fr)); gap: 12px; }
    .finance-card { display: grid; align-content: start; gap: 6px; }
    .finance-card dt { font-weight: 600; }
    .finance-card dd { margin: 0; }
    .finance-card .amount { font-size: 1.4rem; font-weight: 700; }
    .finance-section + .finance-section { margin-block-start: 20px; }
    .finance-period { padding: 16px; margin-block-end: 16px; }
  `
})
export class CourierFinanceComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(CourierApi);
  readonly summary = signal<CourierFinance | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly period = signal<CourierPeriod | null>(null);
  readonly balanceLabel = balanceLabel;
  readonly earnings = [
    { key: 'earned', label: 'إجمالي أرباح التوصيل', detail: 'عمولات الطلبات والمرتجعات' },
    { key: 'postedEarnings', label: 'عمولات مقيدة أو مسوّاة', detail: 'اتقيدت في المحفظة أو دخلت في تسوية' },
    { key: 'pendingEarnings', label: 'عمولات لسه مستحقة', detail: 'في انتظار التسوية' },
    { key: 'settledToCourier', label: 'إجمالي التسويات لصالحك', detail: 'المبالغ المسجلة لك في التسويات، وقد تشمل ردّ مبالغ العملاء' },
    { key: 'walletBalance', label: 'رصيد المحفظة', detail: 'الرصيد الحالي بعد الحركات والتسويات' }
  ] as const;
  readonly cash = [
    { key: 'cashToHandOver', label: 'نقد مطلوب تسليمه', detail: 'تحصيلات العملاء اللي لسه ما سجلتش تسليمها' },
    { key: 'cashAwaitingConfirmation', label: 'نقد في انتظار تأكيد الإدارة', detail: 'تحصيلات سجلت تسليمها ولسه الإدارة ما أكدتهاش' },
    { key: 'pendingRefundReimbursement', label: 'مبالغ ردّ دفعتها للعملاء', detail: 'مبالغ لسه مستنية تتسوّى معاك' }
  ] as const;
  readonly periodCash = [
    { key: 'cashCollected', label: 'إجمالي النقد المحصّل', detail: 'تحصيلات العملاء المسجلة في الفترة' },
    { key: 'cashConfirmed', label: 'نقد أكدته الإدارة', detail: 'من تحصيلات الفترة، حسب حالة التأكيد الحالية' }
  ] as const;
  readonly cashCards = computed(() => this.period() ? [...this.periodCash, ...this.cash] : this.cash);

  constructor() { void this.load(); }

  changePeriod(period: CourierPeriod | null) {
    if (this.loading()) return;
    this.period.set(period);
    this.summary.set(null);
    void this.load();
  }

  async load() {
    if (this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    try {
      this.summary.set(await this.api.finance(this.period() ?? undefined));
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.loading.set(false);
    }
  }
}
