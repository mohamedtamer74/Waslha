import { LanguageService } from './language.service';
import { DatePipe } from '@angular/common';
import { Component, inject, input } from '@angular/core';
import { orderStatuses, returnStatuses } from './delivery-workflow';

export interface TrackingOrder {
  id: number; businessName: string; customerName: string; customerPhone: string; areaName: string;
  deliveryName: string | null; deliveryStatus: number; scheduledDeliveryDate: string; createdAt: string;
}

export interface OrderTracking {
  order: TrackingOrder;
  history: { id: number; date: string; status: number; note: string | null; reason: string | null;
    actor: string | null; courier: string | null; returnId: number | null }[];
  attempts: { id: number; number: number; date: string; courier: string | null; reason: string | null;
    isFree: boolean; returnId: number | null }[];
}

@Component({
  selector: 'wasalha-order-tracking',
  imports: [DatePipe],
  template: `
    @let data = tracking();
    <dl class="admin-detail-grid">
      <div><dt>{{ lang.text('النشاط') }}</dt><dd>{{ data.order.businessName }}</dd></div>
      <div><dt>{{ lang.text('المندوب الحالي') }}</dt><dd>{{ data.order.deliveryName || lang.text('غير مسند') }}</dd></div>
      <div><dt>{{ lang.text('رقم التواصل') }}</dt><dd><bdi>{{ data.order.customerPhone || '—' }}</bdi></dd></div>
      <div><dt>{{ lang.text('موعد التوصيل') }}</dt><dd><bdi>{{ data.order.scheduledDeliveryDate | date:'dd/MM/yyyy HH:mm' }}</bdi></dd></div>
    </dl>
    <section [attr.aria-label]="lang.text('سجل الحالات')">
      <h3>{{ lang.text('سجل الحالات') }}</h3>
      <ol class="timeline">
        @for (event of data.history; track (event.returnId ?? 0) + '-' + event.id) {
          <li>
            <strong>{{ lang.text((event.returnId === null ? statuses : returnStatuses)[event.status]) || lang.text('تحديث حالة') }}</strong>
            @if (event.returnId !== null) { <span class="admin-badge">{{ lang.text('مرتجع #') }}{{ event.returnId }}</span> }
            <div class="admin-subtle"><bdi>{{ event.date | date:'dd/MM/yyyy HH:mm' }}</bdi>
              @if (event.actor) { · بواسطة {{ event.actor }} }
              @if (event.courier && event.courier !== event.actor) { · المندوب {{ event.courier }} }
            </div>
            @if (event.note) { <p>{{ event.note }}</p> }
            @if (event.reason) { <p class="admin-subtle">{{ lang.text('السبب') }} {{ event.reason }}</p> }
          </li>
        } @empty { <li>{{ lang.text('مفيش تغييرات حالة مسجّلة.') }}</li> }
      </ol>
    </section>
    <section [attr.aria-label]="lang.text('سجل المحاولات')">
      <h3>{{ lang.text('محاولات التوصيل والاستلام') }}</h3>
      <ul class="attempts">
        @for (attempt of data.attempts; track (attempt.returnId ?? 0) + '-' + attempt.id) {
          <li><strong>{{ attempt.returnId === null ? lang.text('محاولة توصيل') : lang.text('محاولة استلام مرتجع #') + attempt.returnId }} · {{ attempt.number }}</strong>
            <div class="admin-subtle"><bdi>{{ attempt.date | date:'dd/MM/yyyy HH:mm' }}</bdi>
              @if (attempt.courier) { · {{ attempt.courier }} } @if (attempt.isFree) { · مجانية }
            </div>
            @if (attempt.reason) { <p>{{ lang.text('السبب المسجّل') }} {{ attempt.reason }}</p> }
          </li>
        } @empty { <li class="admin-subtle">{{ lang.text('مفيش محاولات إضافية مسجّلة.') }}</li> }
      </ul>
    </section>
  `,
  styles: `
    h3 { margin-block: 16px 8px; font-size: 1rem; }
    .timeline { list-style: none; margin: 0; padding-inline-start: 14px; border-inline-start: 1px solid var(--line-strong); }
    .timeline li, .attempts li { padding-block: 6px; overflow-wrap: anywhere; }
    .timeline li + li, .attempts li + li { border-block-start: 1px solid var(--line); }
    .timeline .admin-badge { margin-inline-start: 8px; }
    .attempts { padding-inline-start: 15px; }
    li p { margin-block: 3px; }
  `
})
export class OrderTrackingComponent {
  readonly lang = inject(LanguageService);
  readonly tracking = input.required<OrderTracking>();
  readonly statuses = orderStatuses;
  readonly returnStatuses = returnStatuses;
}
