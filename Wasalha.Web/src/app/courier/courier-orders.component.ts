import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ChartNoAxesColumnIncreasing, ClipboardList, LucideAngularModule, PackageCheck } from 'lucide-angular';
import type { Page } from '../admin/admin-api';
import { errorMessage } from '../api';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { LanguageService } from '../language.service';
import { CourierApi, type CourierOrder, type CourierOrderDetail, type CourierPeriod } from './courier-api';
import { CourierJobDialogComponent } from './courier-job-dialog.component';
import { CourierPeriodComponent } from './courier-period.component';

type OrdersView = 'all' | 'current' | 'previous' | 'reports';

@Component({
  imports: [DatePipe, FormsModule, LucideAngularModule, RouterLink, CourierJobDialogComponent, CourierPeriodComponent, SelectFieldComponent],
  templateUrl: './courier-orders.component.html',
  styleUrl: './courier-orders.component.css'
})
export class CourierOrdersComponent {
  private readonly api = inject(CourierApi);
  readonly lang = inject(LanguageService);
  readonly orders = signal<Page<CourierOrder> | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly selectedView = signal<OrdersView>('all');
  readonly status = signal('');
  readonly period = signal<CourierPeriod | null>(null);
  readonly selected = signal<CourierOrderDetail | null>(null);
  readonly opening = signal(false);
  readonly detailError = signal('');
  readonly success = signal('');
  readonly views = [
    { id: 'all', label: 'كل الطلبات', icon: ClipboardList },
    { id: 'current', label: 'الطلبات الحالية', icon: PackageCheck },
    { id: 'previous', label: 'الطلبات السابقة', icon: ClipboardList },
    { id: 'reports', label: 'التقارير', icon: ChartNoAxesColumnIncreasing }
  ] as const;
  private readonly statuses = [
    { id: 0, label: 'قيد الانتظار' },
    { id: 1, label: 'جاهز للتوصيل' },
    { id: 2, label: 'جاري التوصيل' },
    { id: 3, label: 'تم التوصيل' },
    { id: 4, label: 'مرتجع للتاجر' },
    { id: 5, label: 'تم الإلغاء' }
  ];
  readonly statusOptions = computed(() => {
    const view = this.selectedView();
    if (view === 'current') return this.statuses.slice(0, 3);
    if (view === 'previous') return this.statuses.slice(3);
    return this.statuses;
  });
  readonly statusFilterOptions = computed<SelectOption[]>(() => [{ id: '', name: 'كل الحالات' },
    ...this.statusOptions().map(option => ({ id: String(option.id), name: option.label }))]);
  private latestRequest = 0;

  constructor() { void this.load(1); }

  statusLabel(status: number) { return this.statuses[status]?.label ?? '—'; }

  async open(id: number) {
    if (this.opening()) return;
    this.opening.set(true);
    this.detailError.set('');
    this.success.set('');
    try { this.selected.set(await this.api.order(id)); }
    catch (error) { this.detailError.set(errorMessage(error)); }
    finally { this.opening.set(false); }
  }

  saved(message: string) {
    this.selected.set(null);
    this.success.set(message);
    void this.load(this.orders()?.pageIndex ?? 1);
  }

  selectView(view: OrdersView) {
    if (view === this.selectedView()) return;
    this.latestRequest++;
    this.selectedView.set(view);
    this.status.set('');
    this.orders.set(null);
    this.error.set('');
    this.loading.set(false);
    if (view !== 'reports' || this.period()) void this.load(1);
  }

  changeStatus(status: string) {
    this.status.set(status);
    if (this.selectedView() !== 'reports' || this.period()) void this.load(1);
  }

  runReport(period: CourierPeriod) {
    this.period.set(period);
    void this.load(1);
  }

  async load(page: number) {
    const request = ++this.latestRequest;
    const view = this.selectedView();
    const period = view === 'reports' ? this.period() : null;
    if (view === 'reports' && !period) return;

    this.loading.set(true);
    this.error.set('');
    try {
      const filters = { current: view === 'current', previous: view === 'previous', status: this.status(), ...period };
      let result = await this.api.orders(page, filters);
      if (request !== this.latestRequest) return;
      if (!result.data.length && page > 1) result = await this.api.orders(Math.max(1, result.pagesCount), filters);
      if (request === this.latestRequest) this.orders.set(result);
    } catch (error) {
      if (request === this.latestRequest) this.error.set(errorMessage(error));
    } finally {
      if (request === this.latestRequest) this.loading.set(false);
    }
  }
}
