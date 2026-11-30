import { ConnectedPosition, OverlayContainer, OverlayModule } from '@angular/cdk/overlay';
import { ChangeDetectionStrategy, Component, ElementRef, OnDestroy, computed, forwardRef, inject, input, signal, viewChild } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { CalendarDays, ChevronLeft, ChevronRight, LucideAngularModule } from 'lucide-angular';
import { LanguageService } from '../language.service';

interface DayCell {
  iso: string;
  day: number;
  current: boolean;
  today: boolean;
  selected: boolean;
  disabled: boolean;
  aria: string;
}

/** Today's date in Cairo as `Y-m-d`, matching the timezone the API uses. */
function cairoToday(): string {
  const parts = new Intl.DateTimeFormat('en', { timeZone: 'Africa/Cairo', year: 'numeric', month: '2-digit', day: '2-digit' })
    .formatToParts(new Date());
  return ['year', 'month', 'day'].map(type => parts.find(part => part.type === type)?.value).join('-');
}

@Component({
  selector: 'wasalha-date',
  imports: [OverlayModule, LucideAngularModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => DateFieldComponent), multi: true }],
  template: `
    <button type="button" class="date-trigger" cdkOverlayOrigin #origin="cdkOverlayOrigin" #trigger
      [id]="fieldId()" [disabled]="disabled()" [attr.aria-expanded]="open()" aria-haspopup="dialog"
      [attr.aria-controls]="open() ? panelId : null" (click)="toggle()" (keydown)="onKey($event)">
      <span [class.placeholder]="!value()">{{ display() || lang.text('اختر التاريخ') }}</span>
      <lucide-icon [img]="icon" [size]="18" class="date-icon" aria-hidden="true" />
    </button>
    <ng-template cdkConnectedOverlay
      [cdkConnectedOverlayOrigin]="origin" [cdkConnectedOverlayOpen]="open()"
      [cdkConnectedOverlayPositions]="positions" [cdkConnectedOverlayViewportMargin]="10"
      [cdkConnectedOverlayPush]="true"
      (cdkConnectedOverlayAttached)="focusPanel()"
      (overlayOutsideClick)="outside($event)" (detach)="close()">
      <div #panel class="date-panel" tabindex="-1" [id]="panelId" [dir]="dir()"
        role="dialog" [attr.aria-label]="lang.text('تقويم')" (keydown)="onKey($event)">
        <div class="date-head">
          <button type="button" class="date-nav" [attr.aria-label]="lang.text('الشهر السابق')" (click)="shift(-1)">
            <lucide-icon [img]="prevIcon" [size]="16" />
          </button>
          <span class="date-title">{{ monthLabel() }}</span>
          <button type="button" class="date-nav" [attr.aria-label]="lang.text('الشهر التالي')" (click)="shift(1)">
            <lucide-icon [img]="nextIcon" [size]="16" />
          </button>
        </div>
        <div class="date-weekdays" aria-hidden="true">
          @for (label of weekdays(); track $index) { <span>{{ label }}</span> }
        </div>
        <div class="date-grid">
          @for (cell of cells(); track cell.iso) {
            <button type="button" class="date-day" [class.outside]="!cell.current" [class.today]="cell.today"
              [class.selected]="cell.selected" [disabled]="cell.disabled" [attr.aria-label]="cell.aria"
              [attr.aria-pressed]="cell.selected" (click)="pick(cell.iso)">{{ cell.day }}</button>
          }
        </div>
        <div class="date-foot">
          <button type="button" class="date-action" (click)="pick(todayIso())">{{ lang.text('اليوم') }}</button>
          <button type="button" class="date-action" (click)="pick('')">{{ lang.text('مسح') }}</button>
        </div>
      </div>
    </ng-template>
  `
})
export class DateFieldComponent implements ControlValueAccessor, OnDestroy {
  readonly lang = inject(LanguageService);
  private readonly overlayContainer = inject(OverlayContainer);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private dialogHost: HTMLDialogElement | null = null;
  readonly fieldId = input.required<string>();
  /** Earliest selectable date (Y-m-d). Defaults to today; pass null to allow past dates. */
  readonly min = input<string | null | undefined>(undefined);
  /** Latest selectable date (Y-m-d). */
  readonly max = input<string | null | undefined>(undefined);
  readonly open = signal(false);
  readonly disabled = signal(false);
  readonly value = signal('');
  readonly viewYear = signal(0);
  readonly viewMonth = signal(0);
  readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  readonly panel = viewChild<ElementRef<HTMLDivElement>>('panel');
  readonly icon = CalendarDays;
  readonly prevIcon = ChevronLeft;
  readonly nextIcon = ChevronRight;
  readonly positions: ConnectedPosition[] = [
    { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 6 },
    { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -6 },
    { originX: 'end', originY: 'bottom', overlayX: 'end', overlayY: 'top', offsetY: 6 }
  ];
  private change = (_: string) => {};
  private touch = () => {};

  private readonly locale = computed(() => this.lang.language() === 'ar' ? 'ar-EG-u-nu-latn' : 'en-GB');
  readonly todayIso = computed(() => cairoToday());
  private readonly minIso = computed(() => this.min() === undefined ? this.todayIso() : this.min() ?? '');
  private readonly maxIso = computed(() => this.max() ?? '');
  readonly dir = computed(() => this.lang.language() === 'ar' ? 'rtl' : 'ltr');

  get panelId() { return this.fieldId() + '-calendar'; }

  readonly display = computed(() => {
    const value = this.value();
    const parts = value.split('-').map(Number);
    if (parts.length !== 3 || parts.some(part => !part)) return value;
    return this.formatLong(new Date(parts[0], parts[1] - 1, parts[2]));
  });

  readonly monthLabel = computed(() =>
    new Intl.DateTimeFormat(this.locale(), { month: 'long', year: 'numeric' })
      .format(new Date(this.viewYear(), this.viewMonth(), 1)));

  readonly weekdays = computed(() => {
    const format = new Intl.DateTimeFormat(this.locale(), { weekday: 'short' });
    const firstDay = this.firstDay();
    return Array.from({ length: 7 }, (_, index) => format.format(new Date(2023, 0, 1 + ((firstDay + index) % 7))));
  });

  readonly cells = computed<DayCell[]>(() => {
    const year = this.viewYear();
    const month = this.viewMonth();
    const lead = (new Date(year, month, 1).getDay() - this.firstDay() + 7) % 7;
    const daysInMonth = new Date(year, month + 1, 0).getDate();
    const cells: DayCell[] = [];
    for (let i = lead; i > 0; i--) cells.push(this.cell(new Date(year, month, 1 - i), false));
    for (let day = 1; day <= daysInMonth; day++) cells.push(this.cell(new Date(year, month, day), true));
    for (let day = 1; cells.length % 7 !== 0; day++) cells.push(this.cell(new Date(year, month + 1, day), false));
    return cells;
  });

  writeValue(value: string | null) { this.value.set(value ?? ''); }
  registerOnChange(callback: (value: string) => void) { this.change = callback; }
  registerOnTouched(callback: () => void) { this.touch = callback; }
  setDisabledState(disabled: boolean) { this.disabled.set(disabled); if (disabled) this.close(); }

  toggle() { if (this.open()) this.close(); else this.show(); }
  close() {
    if (!this.open()) return;
    this.open.set(false);
    this.touch();
    this.restoreContainer();
  }
  outside(event: MouseEvent) {
    if (!this.trigger().nativeElement.contains(event.target as Node)) this.close();
  }
  onKey(event: KeyboardEvent) {
    if (event.key === 'Escape' && this.open()) { event.preventDefault(); this.close(); this.trigger().nativeElement.focus(); }
  }
  ngOnDestroy() { this.restoreContainer(); }

  shift(months: number) {
    const date = new Date(this.viewYear(), this.viewMonth() + months, 1);
    this.viewYear.set(date.getFullYear());
    this.viewMonth.set(date.getMonth());
  }

  pick(iso: string) {
    if (iso !== this.value()) { this.value.set(iso); this.change(iso); }
    this.close();
    this.trigger().nativeElement.focus();
  }

  focusPanel() { requestAnimationFrame(() => this.panel()?.nativeElement.focus()); }

  private show() {
    if (this.disabled()) return;
    const [year, month] = (this.value() || this.todayIso()).split('-').map(Number);
    this.viewYear.set(year);
    this.viewMonth.set(month - 1);
    this.moveContainer();
    this.open.set(true);
  }

  private cell(date: Date, current: boolean): DayCell {
    const iso = this.toIso(date);
    const min = this.minIso();
    const max = this.maxIso();
    return {
      iso,
      day: date.getDate(),
      current,
      today: iso === this.todayIso(),
      selected: iso === this.value(),
      disabled: (!!min && iso < min) || (!!max && iso > max),
      aria: this.formatLong(date)
    };
  }

  private firstDay() { return this.lang.language() === 'ar' ? 6 : 0; }

  private toIso(date: Date) {
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${date.getFullYear()}-${month}-${day}`;
  }

  private formatLong(date: Date) {
    return new Intl.DateTimeFormat(this.locale(), { day: 'numeric', month: 'long', year: 'numeric' }).format(date);
  }

  /**
   * The calendar is rendered through CDK Overlay in `document.body`. A native `<dialog>` opened
   * with `showModal()` lives in the browser top layer, which always paints above regular body
   * content, so the calendar ends up hidden behind the modal. Moving the overlay container inside
   * the dialog keeps it in the same top layer, above the modal content.
   */
  private moveContainer() {
    const dialog = this.host.nativeElement.closest('dialog');
    const container = this.overlayContainer.getContainerElement();
    if (dialog) {
      this.dialogHost = dialog;
      if (container.parentElement !== dialog) dialog.appendChild(container);
    } else if (container.parentElement && container.parentElement !== document.body) {
      document.body.appendChild(container);
    }
  }

  private restoreContainer() {
    if (!this.dialogHost) return;
    const container = this.overlayContainer.getContainerElement();
    if (container.parentElement !== document.body) document.body.appendChild(container);
    this.dialogHost = null;
  }
}
