import { afterNextRender, Component, computed, ElementRef, inject, Injector, input, output, signal, viewChild } from '@angular/core';
import { ChevronDown, LucideAngularModule, Search, X } from 'lucide-angular';
import { Choice } from '../api';
import { LanguageService } from '../language.service';

let nextPickerId = 0;
const resultLimit = 60;

@Component({
  selector: 'wasalha-delivery-area-picker',
  imports: [LucideAngularModule],
  host: { '(keydown.escape)': 'close($event)' },
  template: `
    <button #trigger type="button" class="coverage-trigger" [attr.aria-label]="lang.text('اختيار مناطق التوصيل')"
      [attr.aria-controls]="panelId" [attr.aria-expanded]="expanded()"
      [attr.aria-describedby]="panelId + '-count'" [disabled]="disabled()" (click)="toggle()">
      <span>{{ lang.text('مناطق التوصيل') }}</span>
      <span class="coverage-count" [id]="panelId + '-count'">{{ selected().length }} {{ lang.text('محددة') }}</span>
      <lucide-icon class="coverage-chevron" [img]="icons.ChevronDown" [size]="17" aria-hidden="true" />
    </button>

    @if (selectedOptions().length) {
      <ul class="coverage-chips" [attr.aria-label]="lang.text('المناطق المحددة')">
        @for (entry of selectedOptions(); track entry.id) {
          <li>
            <button type="button" class="coverage-chip" [disabled]="disabled()"
              [attr.aria-label]="lang.text('إزالة ') + entry.name" (click)="remove(entry.id)">
              {{ entry.name }} <lucide-icon [img]="icons.X" [size]="14" aria-hidden="true" />
            </button>
          </li>
        }
      </ul>
    }

    <div #panel class="coverage-panel" [id]="panelId" [hidden]="!expanded()">
      <div class="coverage-search">
        <lucide-icon [img]="icons.Search" [size]="17" aria-hidden="true" />
        <input #search type="search" [attr.aria-label]="lang.text('ابحث باسم المنطقة أو المدينة')"
          [placeholder]="lang.text('ابحث باسم المنطقة أو المدينة')" [value]="query()" [disabled]="disabled()"
          (input)="query.set(search.value); results.scrollTop = 0" (keydown.enter)="$event.preventDefault()" />
      </div>
      <div #results class="coverage-results" role="group" [attr.aria-label]="lang.text('خيارات مناطق التوصيل')">
        @for (entry of visibleOptions(); track entry.id) {
          <label class="coverage-option">
            <input #checkbox type="checkbox" [checked]="selectedIds().has(entry.id)" [disabled]="disabled()"
              (change)="setSelected(entry.id, checkbox.checked)" />
            <span>{{ entry.name }}</span>
          </label>
        } @empty {
          <p class="coverage-note" role="status">
            {{ options().length ? lang.text('لا توجد مناطق تطابق البحث.') : lang.text('لا توجد مناطق توصيل مسجّلة.') }}
          </p>
        }
      </div>
      @if (matchingOptions().length > visibleOptions().length) {
        <p class="coverage-note">{{ lang.text('عرض أول') }} {{ visibleOptions().length }} {{ lang.text('من') }} {{ matchingOptions().length }}. {{ lang.text('حدّد البحث لعرض المنطقة المطلوبة.') }}</p>
      }
    </div>
  `,
  styles: `
    :host { display: grid; gap: 7px; min-inline-size: 0; }
    .coverage-trigger {
      display: flex; align-items: center; gap: 9px; min-block-size: 44px; padding-inline: 12px;
      text-align: start; background: var(--inset); color: var(--paper);
      border: 1px solid var(--line-strong); border-radius: var(--radius-sm);
    }
    .coverage-trigger:hover { border-color: var(--line-strong); }
    .coverage-count { margin-inline-start: auto; color: var(--admin-muted); font-size: .82rem; white-space: nowrap; }
    .coverage-trigger > .coverage-chevron { color: var(--admin-muted); }
    .coverage-trigger[aria-expanded='true'] > .coverage-chevron { transform: rotate(180deg); }
    .coverage-chips {
      list-style: none; margin: 0; padding: 0; min-inline-size: 0;
      display: flex; flex-wrap: wrap; gap: 6px;
    }
    .coverage-chips li { max-inline-size: 100%; min-inline-size: 0; }
    .coverage-chip {
      display: inline-flex; align-items: center; gap: 8px; max-inline-size: 100%;
      min-block-size: 34px; padding: 4px 10px; overflow-wrap: anywhere; text-align: start;
      color: var(--paper); background: var(--admin-raised); border: 1px solid var(--line-strong); border-radius: var(--radius-sm);
      font-size: .86rem;
    }
    .coverage-chip:hover { border-color: var(--line-strong); }
    .coverage-chip lucide-icon { flex: none; color: var(--admin-muted); }
    .coverage-panel { display: grid; gap: 7px; padding: 8px; border: 1px solid var(--line); border-radius: var(--radius-sm); }
    .coverage-panel[hidden] { display: none; }
    .coverage-search { position: relative; }
    .coverage-search lucide-icon {
      position: absolute; inset-inline-start: 11px; inset-block-start: 50%;
      transform: translateY(-50%); pointer-events: none; color: var(--admin-muted);
    }
    .coverage-search input { padding-inline-start: 36px; }
    .coverage-results { max-block-size: min(32dvh, 220px); overflow: auto; overscroll-behavior: contain; }
    .coverage-option {
      display: flex; align-items: center; gap: 9px; min-block-size: 41px; padding: 5px 8px;
      border-radius: 6px; font-size: .9rem; cursor: pointer; overflow-wrap: anywhere;
    }
    .coverage-option:hover, .coverage-option:has(input:checked) { background: var(--admin-raised); }
    .coverage-option input { width: 16px; min-height: 16px; margin: 0; flex: none; accent-color: var(--text); }
    .coverage-option input:focus-visible { outline: 2px solid var(--paper); outline-offset: 2px; }
    .coverage-note { margin: 4px 5px; color: var(--admin-muted); font-size: .84rem; }
  `
})
export class DeliveryAreaPickerComponent {
  readonly options = input.required<readonly Choice[]>();
  readonly selected = input.required<readonly number[]>();
  readonly disabled = input(false);
  readonly selectionChange = output<number[]>();
  readonly lang = inject(LanguageService);

  readonly icons = { ChevronDown, Search, X };
  readonly panelId = 'delivery-coverage-' + ++nextPickerId;
  readonly expanded = signal(false);
  readonly query = signal('');
  readonly selectedIds = computed(() => new Set(this.selected()));
  private readonly optionNames = computed(() => new Map(this.options().map(entry => [entry.id, entry.name])));
  readonly selectedOptions = computed(() => this.selected().map(id => ({
    id, name: this.optionNames().get(id) ?? this.lang.text('منطقة رقم ') + id
  })));
  private readonly searchableOptions = computed(() => this.options().map(entry => ({
    entry, words: normalizedSearch(entry.name)
  })));
  readonly matchingOptions = computed(() => {
    const terms = normalizedSearch(this.query()).trim().split(/\s+/).filter(Boolean);
    if (!terms.length) return this.options();
    return this.searchableOptions().filter(({ words }) => terms.every(term => words.includes(term)))
      .map(({ entry }) => entry);
  });
  readonly visibleOptions = computed(() => this.matchingOptions().slice(0, resultLimit));

  private readonly injector = inject(Injector);
  private readonly triggerButton = viewChild.required<ElementRef<HTMLButtonElement>>('trigger');
  private readonly panel = viewChild.required<ElementRef<HTMLDivElement>>('panel');
  private readonly searchField = viewChild.required<ElementRef<HTMLInputElement>>('search');

  toggle() {
    this.expanded.update(expanded => !expanded);
    if (this.expanded()) {
      afterNextRender(() => {
        if (!this.expanded()) return;
        this.searchField().nativeElement.focus({ preventScroll: true });
        this.panel().nativeElement.scrollIntoView({ block: 'nearest' });
      }, { injector: this.injector });
    }
  }

  close(event: Event) {
    if (!this.expanded()) return;
    event.preventDefault();
    event.stopPropagation();
    this.expanded.set(false);
    this.triggerButton().nativeElement.focus();
  }

  setSelected(id: number, checked: boolean) {
    if (this.disabled() || checked === this.selectedIds().has(id)) return;
    this.selectionChange.emit(checked ? [...this.selected(), id] : this.selected().filter(value => value !== id));
  }

  remove(id: number) {
    this.setSelected(id, false);
    this.triggerButton().nativeElement.focus();
  }
}

function normalizedSearch(value: string) {
  return value.normalize('NFKD').replace(/[\p{M}ـ]/gu, '')
    .replace(/ى/g, 'ي').replace(/ة/g, 'ه').toLowerCase();
}
