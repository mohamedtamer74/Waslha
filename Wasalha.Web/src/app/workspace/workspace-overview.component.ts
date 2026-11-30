import { LanguageService } from "../language.service";
import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AutoAnimateDirective } from '../auto-animate.directive';
import { SelectFieldComponent } from '../controls/select-field.component';
import { HotToastService } from '@ngxpert/hot-toast';
import { BaseChartDirective, provideCharts } from 'ng2-charts';
import { ArcElement, DoughnutController, Legend, Tooltip, type ChartData, type ChartOptions } from 'chart.js';
import { NgxSkeletonLoaderModule } from 'ngx-skeleton-loader';
import { AdminApi } from '../admin/admin-api';
import { errorMessage, type Choice } from '../api';
import { orderStatuses } from '../delivery-workflow';
import { MerchantApi } from '../merchant/merchant-api';
import type { WorkspaceOverview } from './workspace-overview';

@Component({
  imports: [AutoAnimateDirective, BaseChartDirective, DatePipe, DecimalPipe, FormsModule, NgxSkeletonLoaderModule, RouterLink, SelectFieldComponent],
  providers: [provideCharts({ registerables: [DoughnutController, ArcElement, Tooltip, Legend] })],
  templateUrl: './workspace-overview.component.html',
  styleUrl: './workspace-overview.component.css'
})
export class WorkspaceOverviewComponent {
  readonly lang = inject(LanguageService);
  private readonly adminApi = inject(AdminApi);
  private readonly merchantApi = inject(MerchantApi);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(HotToastService);
  readonly role: 'admin' | 'merchant' | 'employee' = this.route.snapshot.data['overviewRole'];
  readonly root = this.role === 'admin' ? '/dashboard' : this.role === 'employee' ? '/employee' : '/merchant';
  readonly title = { admin: 'لوحة الأدمن', merchant: 'لوحة التاجر', employee: 'لوحة موظف التاجر' }[this.role];
  readonly selected = signal<number | null>(null);
  readonly businesses = signal<Choice[]>([]);
  readonly businessOptions = computed<Choice[]>(() => [
    { id: 0, name: this.role === 'employee' ? 'كل الأنشطة المسندة' : 'كل الأنشطة' },
    ...this.businesses()
  ]);
  readonly overview = signal<WorkspaceOverview | null>(null);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly notice = signal('');
  readonly statuses = orderStatuses;
  readonly metrics = [
    { key: 'totalOrders', label: 'إجمالي الطلبات' },
    { key: 'pendingOrders', label: 'في انتظار الإسناد' },
    { key: 'activeOrders', label: 'قيد التوصيل' },
    { key: 'deliveredOrders', label: 'تم توصيلها' },
    { key: 'totalReturns', label: 'إجمالي المرتجعات' },
    { key: 'openReturns', label: 'مرتجعات مفتوحة' }
  ] as const;
  readonly skeletonSlots = [0, 1, 2, 3, 4, 5];
  readonly skeletonTheme = { 'height': '14px', 'border-radius': '8px', 'margin-bottom': '8px' };
  readonly chartOptions: ChartOptions<'doughnut'> = {
    responsive: true,
    maintainAspectRatio: false,
    cutout: '68%',
    plugins: {
      legend: {
        position: 'bottom',
        labels: {
          color: '#8a8a8e', usePointStyle: true, pointStyle: 'circle',
          boxWidth: 8, boxHeight: 8, padding: 16, font: { family: 'IBM Plex Sans Arabic', size: 12 }
        }
      }
    }
  };
  readonly statusChart = computed<ChartData<'doughnut'>>(() => {
    const data = this.overview();
    return {
      labels: [this.lang.text('في انتظار الإسناد'), this.lang.text('قيد التوصيل'), this.lang.text('تم توصيلها')],
      datasets: [{
        data: [data?.pendingOrders ?? 0, data?.activeOrders ?? 0, data?.deliveredOrders ?? 0],
        backgroundColor: ['#d9a441', '#22c550', '#8a8a8e'],
        borderColor: 'transparent', borderWidth: 0, hoverOffset: 4
      }]
    };
  });
  private request = 0;

  constructor() { void this.load(); }

  selectBusiness(id: number | null) {
    this.selected.set(id);
    this.notice.set('');
    void this.load();
  }

  async load(notify = false) {
    const request = ++this.request;
    const id = this.selected();
    this.loading.set(true);
    this.overview.set(null);
    this.error.set('');
    try {
      const summary = await (this.role === 'admin' ? this.adminApi.overview(id) : this.merchantApi.overview(id));
      if (request !== this.request) return;
      this.businesses.set(summary.businesses);
      this.overview.set(summary);
      if (notify) this.toast.success(this.lang.text('تم تحديث الملخص.'));
    } catch (error) {
      if (request !== this.request) return;
      if (id !== null && error instanceof HttpErrorResponse && error.status === 404) {
        this.selected.set(null);
        this.notice.set('النشاط المحدد مبقاش متاح لحسابك. تم عرض الأنشطة المتاحة.');
        void this.load();
        return;
      }
      const message = errorMessage(error);
      this.error.set(message);
      if (notify) this.toast.error(message);
    } finally {
      if (request === this.request) this.loading.set(false);
    }
  }
}
