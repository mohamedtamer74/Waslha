import { ConnectedPosition, OverlayContainer, OverlayModule } from '@angular/cdk/overlay';
import { ChangeDetectionStrategy, Component, ElementRef, OnDestroy, computed, forwardRef, inject, input, output, signal, viewChild } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { Check, ChevronDown, LucideAngularModule, Search } from 'lucide-angular';
import { LanguageService } from '../language.service';

export type SelectValue = number | string | boolean | null;
export interface SelectOption { id: SelectValue; name: string }

/** Normalizes Arabic/Latin text so search ignores diacritics, hamza and letter variants. */
function normalize(value: string): string {
  return value
    .toLowerCase()
    .replace(/[\u064B-\u0652\u0640]/g, '')
    .replace(/[أإآٱ]/g, 'ا')
    .replace(/ى/g, 'ي')
    .replace(/ة/g, 'ه')
    .trim();
}

@Component({
  selector: 'wasalha-select',
  imports: [OverlayModule, LucideAngularModule],
  changeDetection: ChangeDetectionStrategy.OnPush,
  providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => SelectFieldComponent), multi: true }],
  template: `
    <button type="button" role="combobox" class="select-trigger" cdkOverlayOrigin #origin="cdkOverlayOrigin" #trigger
      [id]="fieldId()" [disabled]="blocked() || disabled()" [attr.aria-expanded]="open()"
      [attr.aria-labelledby]="fieldId() + '-label'" [attr.aria-controls]="open() ? listId : null"
      [attr.aria-activedescendant]="activeOptionId" [attr.aria-invalid]="invalid() || null" aria-haspopup="listbox"
      (click)="toggle()" (keydown)="onKey($event)" (blur)="touch()">
      <span [class.placeholder]="selectedLabel() === undefined">{{ lang.text(selectedLabel() ?? placeholder()) }}</span>
      <lucide-icon [img]="chevron" [size]="16" [class.rotated]="open()" />
    </button>
    <ng-template cdkConnectedOverlay
      [cdkConnectedOverlayOrigin]="origin" [cdkConnectedOverlayOpen]="open()"
      [cdkConnectedOverlayWidth]="trigger.offsetWidth" [cdkConnectedOverlayPositions]="positions"
      [cdkConnectedOverlayViewportMargin]="10" [cdkConnectedOverlayPush]="true"
      (cdkConnectedOverlayAttached)="focusSearch()"
      (overlayOutsideClick)="outside($event)" (detach)="close()">
      <div class="select-menu">
        <div class="select-search">
          <lucide-icon [img]="searchIcon" [size]="15" aria-hidden="true" />
          <input type="text" role="combobox" autocomplete="off" spellcheck="false"
            [attr.id]="fieldId() + '-search'" [attr.aria-controls]="listId" [attr.aria-expanded]="open()"
            [attr.aria-activedescendant]="activeOptionId" [attr.aria-labelledby]="fieldId() + '-label'"
            [placeholder]="lang.text('ابحث…')" [value]="query()" [disabled]="blocked() || disabled()"
            (input)="onQuery($event)" (keydown)="onKey($event)" />
        </div>
        <div class="select-options" role="listbox" [id]="listId" [attr.aria-labelledby]="fieldId() + '-label'">
          @for (option of filtered(); track option.id; let i = $index) {
            <div role="option" class="select-option" [class.option-active]="i === active()"
              [id]="optionId(i)" [attr.aria-selected]="value() === option.id"
              (mousedown)="$event.preventDefault()" (click)="select(option.id)" (pointerenter)="active.set(i)">
              <span>{{ lang.text(option.name) }}</span>
              @if (value() === option.id) { <lucide-icon [img]="check" [size]="16" /> }
            </div>
          } @empty {
            <div class="select-empty">{{ lang.text('مفيش نتائج مطابقة') }}</div>
          }
        </div>
      </div>
    </ng-template>
  `
})
export class SelectFieldComponent implements ControlValueAccessor, OnDestroy {
  readonly lang = inject(LanguageService);
  private readonly overlayContainer = inject(OverlayContainer);
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private dialogHost: HTMLDialogElement | null = null;
  readonly fieldId = input.required<string>();
  readonly placeholder = input.required<string>();
  readonly options = input<SelectOption[]>([]);
  readonly blocked = input(false);
  readonly invalid = input(false);
  readonly selected = output<SelectValue>();
  readonly open = signal(false);
  readonly disabled = signal(false);
  readonly active = signal(-1);
  readonly value = signal<SelectValue>(null);
  readonly query = signal('');
  readonly filtered = computed(() => {
    const term = normalize(this.query());
    const options = this.options();
    return term ? options.filter(option => normalize(option.name).includes(term)) : options;
  });
  readonly trigger = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  readonly chevron = ChevronDown;
  readonly check = Check;
  readonly searchIcon = Search;
  readonly positions: ConnectedPosition[] = [
    { originX: 'start', originY: 'bottom', overlayX: 'start', overlayY: 'top', offsetY: 6 },
    { originX: 'start', originY: 'top', overlayX: 'start', overlayY: 'bottom', offsetY: -6 }
  ];
  private change = (_: SelectValue) => {};
  private touched = () => {};

  get listId() { return this.fieldId() + '-choices'; }
  get activeOptionId() { return this.open() && this.active() >= 0 ? this.optionId(this.active()) : null; }
  optionId(index: number) { return this.listId + '-' + index; }
  selectedLabel() { return this.options().find(option => option.id === this.value())?.name; }
  writeValue(value: SelectValue) { this.value.set(value); }
  registerOnChange(callback: (value: SelectValue) => void) { this.change = callback; }
  registerOnTouched(callback: () => void) { this.touched = callback; }
  setDisabledState(disabled: boolean) { this.disabled.set(disabled); if (disabled) this.close(); }
  touch() { this.touched(); }

  toggle() { if (this.open()) this.close(); else this.show(); }
  close() {
    if (!this.open()) return;
    this.open.set(false);
    this.query.set('');
    this.active.set(-1);
    this.restoreContainer();
  }
  outside(event: MouseEvent) {
    if (!this.trigger().nativeElement.contains(event.target as Node)) this.close();
  }

  ngOnDestroy() { this.restoreContainer(); }

  /**
   * The dropdown is rendered through CDK Overlay in `document.body`. A native `<dialog>` opened
   * with `showModal()` lives in the browser top layer, which always paints above regular body
   * content, so the dropdown ends up hidden behind the modal. Moving the overlay container inside
   * the dialog keeps the dropdown in the same top layer, above the modal content.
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

  focusSearch() {
    requestAnimationFrame(() => {
      const input = document.getElementById(this.fieldId() + '-search') as HTMLInputElement | null;
      if (input && !input.disabled) input.focus();
    });
  }

  private show() {
    if (this.blocked() || this.disabled()) return;
    this.moveContainer();
    this.query.set('');
    this.open.set(true);
    const matching = this.options().findIndex(option => option.id === this.value());
    this.highlight(this.options().length ? Math.max(0, matching) : -1);
  }

  onQuery(event: Event) {
    this.query.set((event.target as HTMLInputElement).value);
    const options = this.filtered();
    this.highlight(options.length ? 0 : -1);
  }

  select(value: SelectValue) {
    if (this.blocked() || this.disabled()) return;
    if (value !== this.value()) {
      this.value.set(value);
      this.change(value);
      this.selected.emit(value);
    }
    this.close();
    this.trigger().nativeElement.focus();
  }

  onKey(event: KeyboardEvent) {
    const key = event.key;
    const options = this.filtered();
    if (key === 'Escape' || key === 'Tab') {
      if (key === 'Escape' && this.open()) event.preventDefault();
      this.close();
    } else if (key === 'ArrowDown' || key === 'ArrowUp') {
      event.preventDefault();
      if (!this.open()) this.show();
      else if (options.length) this.highlight((this.active() + (key === 'ArrowDown' ? 1 : -1) + options.length) % options.length);
    } else if (this.open() && (key === 'Home' || key === 'End')) {
      event.preventDefault();
      if (options.length) this.highlight(key === 'Home' ? 0 : options.length - 1);
    } else if (key === 'Enter') {
      event.preventDefault();
      const option = options[this.active()];
      if (!this.open()) this.show();
      else if (option) this.select(option.id);
    } else if (key === ' ' && !this.open()) {
      event.preventDefault();
      this.show();
    }
  }

  private highlight(index: number) {
    this.active.set(index);
    if (index >= 0) requestAnimationFrame(() => document.getElementById(this.optionId(index))?.scrollIntoView({ block: 'nearest' }));
  }
}
