import { LanguageService } from "../language.service";
import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AdminApi } from '../admin/admin-api';
import { errorMessage } from '../api';
import { CourierApi } from '../courier/courier-api';

@Component({
  imports: [DecimalPipe, RouterLink],
  styleUrl: './workspace-overview.component.css',
  template: `
    <header class="admin-heading">
      <h1>{{ accounting ? lang.text('لوحة المحاسب') : lang.text('لوحة المندوب') }}</h1>
      <button type="button" class="button secondary compact" [disabled]="loading()" (click)="load()">{{ lang.text('تحديث') }}</button>
    </header>
    <nav class="admin-panel overview-toolbar" [attr.aria-label]="lang.text('روابط لوحة التحكم')">
      <div class="overview-links">
        @for (link of links; track link.path) {
          <a class="button secondary compact" [routerLink]="link.path">{{ lang.text(link.label) }}</a>
        }
      </div>
    </nav>
    @if (loading()) { <p class="admin-empty" role="status">{{ lang.text('جارٍ تحميل الملخص…') }}</p> }
    @else if (error()) { <p class="admin-banner" role="alert">{{ lang.text(error()) }}</p> }
    @else {
      <dl class="overview-metrics" [attr.aria-label]="lang.text('مؤشرات لوحة التحكم')">
        @for (card of cards(); track card.label) {
          <div class="admin-panel">
            <dt>{{ lang.text(card.label) }}</dt>
            <dd><bdi>{{ card.amount | number:(card.money ? '1.2-2' : '1.0-0') }}</bdi>@if (card.money) { {{ lang.text('ج.م') }} }</dd>
          </div>
        }
      </dl>
      @if (accounting) {
        <p class="admin-subtle">{{ lang.text('المبيعات هنا قيمة الطلبات المسلّمة النهارده قبل المرتجعات. النقد المعلّق يشمل كل التحصيلات اللي لسه ما اتأكدش استلامها.') }}</p>
      } @else {
        <p class="admin-subtle">{{ lang.text('الطلبات والمرتجعات الحالية تشمل كل الشغل المسند لك لسه مفتوح، حتى لو اتسند قبل النهارده.') }}</p>
      }
    }
  `
})
export class RoleOverviewComponent {
  readonly lang = inject(LanguageService);
  private readonly adminApi = inject(AdminApi);
  private readonly courierApi = inject(CourierApi);
  readonly accounting = inject(ActivatedRoute).snapshot.data['accountingOverview'] === true;
  readonly loading = signal(false);
  readonly error = signal('');
  readonly cards = signal<{ label: string; amount: number; money?: boolean }[]>([]);
  readonly links = this.accounting ? [
    { label: 'التحصيل والتسويات', path: '/accounting/delivery-finance' },
    { label: 'المحافظ', path: '/accounting/wallets' },
    { label: 'التقارير المالية', path: '/accounting/reports' },
    { label: 'صافي أرباح التوصيل', path: '/accounting/company-profit' }
  ] : [
    { label: 'طلباتي', path: '/courier/orders' },
    { label: 'مرتجعاتي', path: '/courier/returns' },
    { label: 'أرباحي والتحصيل', path: '/courier/finance' },
    { label: 'موقعي', path: '/courier/location' }
  ];

  constructor() { void this.load(); }

  async load() {
    if (this.loading()) return;
    this.loading.set(true);
    this.error.set('');
    try {
      if (this.accounting) {
        const summary = await this.adminApi.accountingOverview();
        this.cards.set([
          { label: 'مبيعات الطلبات المسلّمة اليوم', amount: summary.salesToday, money: true },
          { label: 'النقد المحصّل اليوم', amount: summary.cashToday, money: true },
          { label: 'النقد المعلّق', amount: summary.openCash, money: true }
        ]);
      } else {
        const summary = await this.courierApi.overview();
        this.cards.set([
          { label: 'الطلبات الحالية', amount: summary.activeOrders },
          { label: 'المرتجعات المفتوحة', amount: summary.openReturns },
          { label: 'الطلبات اللي سلّمتها اليوم', amount: summary.deliveredToday },
          { label: 'عمولات اليوم', amount: summary.earnedToday, money: true },
          { label: 'النقد المعلّق للتسليم والتأكيد', amount: summary.openCash, money: true }
        ]);
      }
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.loading.set(false);
    }
  }
}
