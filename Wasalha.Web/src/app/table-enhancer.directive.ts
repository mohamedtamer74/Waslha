import { AfterViewInit, Directive, ElementRef, OnDestroy, inject } from '@angular/core';

const ARABIC_DIGITS = '٠١٢٣٤٥٦٧٨٩';
const PERSIAN_DIGITS = '۰۱۲۳۴۵۶۷۸۹';
const collator = new Intl.Collator('ar', { numeric: true, sensitivity: 'base' });

function toAsciiDigits(value: string) {
  return value.replace(/[٠-٩۰-۹]/g, digit => {
    const arabic = ARABIC_DIGITS.indexOf(digit);
    return String(arabic >= 0 ? arabic : PERSIAN_DIGITS.indexOf(digit));
  });
}

/** Compare key for a cell: dates → epoch, numbers → numeric, otherwise text. */
function sortKey(text: string): number | string {
  const normalized = toAsciiDigits(text).trim();
  const dayFirst = normalized.match(/^(\d{1,2})[/.-](\d{1,2})[/.-](\d{4})(?:\s+(\d{1,2}):(\d{2}))?/);
  if (dayFirst && +dayFirst[2] <= 12 && +dayFirst[1] <= 31) {
    return Date.UTC(+dayFirst[3], +dayFirst[2] - 1, +dayFirst[1], +(dayFirst[4] ?? 0), +(dayFirst[5] ?? 0));
  }
  const iso = normalized.match(/^(\d{4})-(\d{2})-(\d{2})/);
  if (iso) return Date.UTC(+iso[1], +iso[2] - 1, +iso[3]);
  const numeric = normalized.replace(/[^\d.-]/g, '');
  if (/^-?\d+(\.\d+)?$/.test(numeric)) return Number(numeric);
  return normalized;
}

function compareCells(left?: HTMLTableCellElement, right?: HTMLTableCellElement): number {
  const a = sortKey(left?.textContent ?? '');
  const b = sortKey(right?.textContent ?? '');
  if (typeof a === 'number' && typeof b === 'number') return a - b;
  return collator.compare(String(a), String(b));
}

interface TableState {
  headers: HTMLTableCellElement[];
  column: number;
  ascending: boolean;
}

/**
 * Adds client-side column sorting to every `.admin-table` inside the host
 * (sticky headers are styled in admin-tables.css). Columns are sortable when
 * they have a header label and text content; opt out with `data-sort="none"`.
 */
@Directive({ selector: '[wasalha-tables]', standalone: true })
export class SortableTablesDirective implements AfterViewInit, OnDestroy {
  private readonly host = inject<ElementRef<HTMLElement>>(ElementRef);
  private readonly states = new Map<HTMLTableElement, TableState>();
  private observer?: MutationObserver;

  ngAfterViewInit() {
    this.observer = new MutationObserver(() => this.sync());
    this.observer.observe(this.host.nativeElement, { childList: true, subtree: true });
    this.sync();
  }

  ngOnDestroy() {
    this.observer?.disconnect();
    this.states.clear();
  }

  private sync() {
    for (const table of Array.from(this.host.nativeElement.querySelectorAll<HTMLTableElement>('table.admin-table'))) {
      const state = this.states.get(table);
      if (!state) this.prepare(table);
      else if (state.column >= 0) this.apply(table, state);
    }
    for (const table of Array.from(this.states.keys())) {
      if (!table.isConnected) this.states.delete(table);
    }
  }

  /** Wire up sortable headers once the table has a header row and data rows. */
  private prepare(table: HTMLTableElement) {
    const body = table.tBodies[0];
    const headRow = table.tHead?.rows[table.tHead.rows.length - 1];
    if (!body || !headRow || !body.rows.length) return;
    const rows = Array.from(body.rows);
    const state: TableState = { headers: [], column: -1, ascending: true };
    Array.from(headRow.cells).forEach((header, index) => {
      if (header.getAttribute('data-sort') === 'none' || header.colSpan > 1) return;
      if (!header.textContent?.trim()) return;
      if (!rows.some(row => row.cells[index]?.textContent?.trim())) return;
      header.classList.add('admin-sort');
      header.tabIndex = 0;
      header.setAttribute('aria-sort', 'none');
      header.addEventListener('click', () => this.sort(table, state, header, index));
      header.addEventListener('keydown', (event: KeyboardEvent) => {
        if (event.key === 'Enter' || event.key === ' ') {
          event.preventDefault();
          this.sort(table, state, header, index);
        }
      });
      state.headers.push(header);
    });
    this.states.set(table, state);
  }

  private sort(table: HTMLTableElement, state: TableState, header: HTMLTableCellElement, column: number) {
    if (state.column === column) state.ascending = !state.ascending;
    else { state.column = column; state.ascending = true; }
    for (const cell of state.headers) {
      cell.setAttribute('aria-sort', cell === header ? (state.ascending ? 'ascending' : 'descending') : 'none');
    }
    this.apply(table, state);
  }

  private apply(table: HTMLTableElement, state: TableState) {
    const body = table.tBodies[0];
    if (!body) return;
    const rows = Array.from(body.rows);
    if (rows.length < 2) return;
    const direction = state.ascending ? 1 : -1;
    const sorted = [...rows].sort((a, b) => direction * compareCells(a.cells[state.column], b.cells[state.column]));
    if (sorted.every((row, index) => row === rows[index])) return;
    const fragment = document.createDocumentFragment();
    for (const row of sorted) fragment.appendChild(row);
    body.appendChild(fragment);
  }
}
