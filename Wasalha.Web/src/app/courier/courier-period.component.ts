import { Component, effect, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { DateFieldComponent } from '../controls/date-field.component';
import { LanguageService } from '../language.service';
import type { CourierPeriod } from './courier-api';

@Component({
  selector: 'wasalha-courier-period',
  imports: [FormsModule, DateFieldComponent],
  styleUrl: './courier-orders.component.css',
  template: `
    <form class="courier-report-form" (ngSubmit)="apply()">
      <label>{{ lang.text('من تاريخ') }}<wasalha-date fieldId="courier-period-from" [min]="null" name="from" [(ngModel)]="from" /></label>
      <label>{{ lang.text('إلى تاريخ') }}<wasalha-date fieldId="courier-period-to" [min]="null" name="to" [(ngModel)]="to" /></label>
      <button class="button primary compact" type="submit" [disabled]="loading()">{{ lang.text('عرض التقرير') }}</button>
    </form>
    @if (invalid()) { <p role="alert">{{ lang.text('تاريخ البداية لازم يسبق تاريخ النهاية أو يساويه.') }}</p> }
  `
})
export class CourierPeriodComponent {
  readonly lang = inject(LanguageService);
  readonly period = input<CourierPeriod | null>(null);
  readonly loading = input(false);
  readonly applied = output<CourierPeriod>();
  readonly invalid = signal(false);
  from = '';
  to = '';

  constructor() {
    effect(() => {
      const current = this.period();
      if (current) { this.from = current.from; this.to = current.to; }
    });
  }

  apply() {
    this.invalid.set(!this.from || !this.to || this.from > this.to);
    if (!this.invalid()) this.applied.emit({ from: this.from, to: this.to });
  }
}
