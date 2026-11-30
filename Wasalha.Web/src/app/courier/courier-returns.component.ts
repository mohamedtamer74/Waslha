import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import type { Page } from '../admin/admin-api';
import { errorMessage } from '../api';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { returnStatuses, returnTypes, type ReturnOrder } from '../delivery-workflow';
import { LanguageService } from '../language.service';
import { CourierApi, type CourierPeriod } from './courier-api';
import { CourierJobDialogComponent } from './courier-job-dialog.component';
import { CourierPeriodComponent } from './courier-period.component';

type ReturnsView = 'all' | 'current' | 'previous' | 'reports';

@Component({
  imports: [DatePipe, FormsModule, RouterLink, CourierJobDialogComponent, CourierPeriodComponent, SelectFieldComponent],
  styleUrl: './courier-orders.component.css',
  template: `
    <header class="admin-heading">
      <div><h1>{{ lang.text('مرتجعاتي') }}</h1><p>{{ lang.text('طلبات الاستلام من العملاء المسندة لك.') }}</p></div>
      <a class="button secondary" routerLink="/courier/orders">{{ lang.text('طلباتي') }}</a>
    </header>
    @if (success()) { <p class="admin-banner success" role="status">{{ lang.text(success()) }}</p> }
    <div class="courier-order-views" role="group" [attr.aria-label]="lang.text('عرض المرتجعات')">
      @for (view of views; track view.id) {
        <button type="button" [attr.aria-pressed]="selectedView() === view.id" (click)="changeView(view.id)">
          {{ lang.text(view.label) }}
        </button>
      }
    </div>
    <section class="admin-panel" [attr.aria-label]="lang.text('المرتجعات المسندة')">
      <div class="courier-order-toolbar">
        @if (selectedView() === 'reports') {
          <wasalha-courier-period [period]="period()" [loading]="loading()" (applied)="runReport($event)" />
        }
        <label class="courier-status-filter">{{ lang.text('الحالة') }}
          <wasalha-select fieldId="courier-return-status" placeholder="كل الحالات" [options]="statusFilterOptions()"
            [ngModel]="status()" (ngModelChange)="changeStatus($any($event))" />
        </label>
      </div>
      @let result = page();
      @if (loading()) { <p class="admin-empty" role="status">{{ lang.text('جارٍ التحميل…') }}</p> }
      @else if (error()) {
        <div class="admin-empty"><p role="alert">{{ lang.text(error()) }}</p><button class="button secondary" type="button"
          (click)="load(page()?.pageIndex ?? 1)">{{ lang.text('إعادة المحاولة') }}</button></div>
      } @else if (result) {
        @if (selectedView() === 'reports') { <p class="admin-toolbar">{{ lang.text('المرتجعات المطابقة') }} {{ result.itemsCount }}</p> }
        @if (result.data.length) {
          <div class="admin-table-scroll" tabindex="0" role="region" [attr.aria-label]="lang.text('جدول المرتجعات')">
            <table class="admin-table"><thead><tr><th>{{ lang.text('المرتجع') }}</th><th>{{ lang.text('العميل') }}</th><th>{{ lang.text('المنطقة') }}</th><th>{{ lang.text('الحالة') }}</th><th>{{ lang.text('التفاصيل') }}</th></tr></thead>
              <tbody>@for (row of result.data; track row.id) {
                <tr><td>#{{ row.id }} · {{ lang.text(types[row.returnStatus]) }}<div class="admin-subtle">{{ lang.text('الطلب #') }}{{ row.orderId }}</div></td>
                  <td>{{ row.customerName }}
                    @if (selectedView() === 'reports') {
                      <div class="admin-subtle">{{ lang.text('تاريخ الإنشاء') }} <bdi>{{ row.createDate | date:'dd/MM/yyyy' }}</bdi></div>
                    }
                  </td><td>{{ row.areaName }}</td><td>{{ lang.text(statuses[row.deliveryStatus]) }}</td>
                  <td><button class="button secondary compact" type="button" (click)="selected.set(row)">{{ lang.text('فتح المرتجع') }}</button></td></tr>
              }</tbody>
            </table>
          </div>
        } @else { <p class="admin-empty">{{ lang.text('مفيش مرتجعات مسندة لك.') }}</p> }
        @if (result.pagesCount > 1 || result.pageIndex > 1) {
          <div class="admin-pagination"><button class="button secondary compact" type="button" [disabled]="result.pageIndex <= 1"
            (click)="load(result.pageIndex - 1)">{{ lang.text('السابق') }}</button><span>{{ result.pageIndex }} {{ lang.text('من') }} {{ result.pagesCount }}</span>
            <button class="button secondary compact" type="button" [disabled]="result.pageIndex >= result.pagesCount"
            (click)="load(result.pageIndex + 1)">{{ lang.text('التالي') }}</button></div>
        }
      } @else { <p class="admin-empty">{{ lang.text('اختار فترة لعرض المرتجعات حسب تاريخ إنشائها.') }}</p> }
    </section>
    @if (selected(); as row) {
      <wasalha-courier-job-dialog [order]="row" (dismissed)="selected.set(null)" (saved)="saved($event)" />
    }
  `
})
export class CourierReturnsComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(CourierApi);
  readonly page = signal<Page<ReturnOrder> | null>(null);
  readonly selected = signal<ReturnOrder | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly success = signal('');
  readonly statuses = returnStatuses;
  readonly types = returnTypes;
  readonly selectedView = signal<ReturnsView>('all');
  readonly status = signal('');
  readonly period = signal<CourierPeriod | null>(null);
  readonly views = [
    { id: 'all', label: 'كل المرتجعات' },
    { id: 'current', label: 'المرتجعات الحالية' },
    { id: 'previous', label: 'المرتجعات السابقة' },
    { id: 'reports', label: 'تقارير المرتجعات' }
  ] as const;
  readonly statusOptions = computed(() => {
    const view = this.selectedView();
    return this.statuses.map((label, id) => ({ label, id }))
      .filter(option => view === 'current' ? option.id === 1 || option.id === 2
        : view !== 'previous' || option.id >= 3);
  });
  readonly statusFilterOptions = computed<SelectOption[]>(() => [{ id: '', name: 'كل الحالات' },
    ...this.statusOptions().map(option => ({ id: String(option.id), name: option.label }))]);
  private latestRequest = 0;

  constructor() { void this.load(1); }

  changeView(view: ReturnsView) {
    if (view === this.selectedView()) return;
    this.selectedView.set(view);
    this.status.set('');
    this.page.set(null);
    void this.load(1);
  }

  changeStatus(status: string) {
    this.status.set(status);
    void this.load(1);
  }

  runReport(period: CourierPeriod) {
    this.period.set(period);
    void this.load(1);
  }

  async load(index: number) {
    const request = ++this.latestRequest;
    const selected = this.selectedView();
    const period = selected === 'reports' ? this.period() : null;
    const view = selected === 'reports' ? 'all' : selected;
    const status = this.status();
    this.error.set('');
    if (selected === 'reports' && !period) {
      this.loading.set(false);
      return;
    }
    this.loading.set(true);
    try {
      let result = await this.api.returns(index, view, status, period ?? undefined);
      if (request !== this.latestRequest) return;
      if (!result.data.length && index > 1)
        result = await this.api.returns(Math.max(1, result.pagesCount), view, status, period ?? undefined);
      if (request === this.latestRequest) this.page.set(result);
    } catch (error) {
      if (request === this.latestRequest) this.error.set(errorMessage(error));
    } finally {
      if (request === this.latestRequest) this.loading.set(false);
    }
  }

  saved(message: string) {
    this.selected.set(null);
    this.success.set(message);
    void this.load(this.page()?.pageIndex ?? 1);
  }
}
