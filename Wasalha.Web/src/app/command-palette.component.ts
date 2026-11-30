import { CdkTrapFocus } from '@angular/cdk/a11y';
import { Component, HostListener, computed, inject, linkedSignal, signal } from '@angular/core';
import { ArrowDown, ArrowUp, CornerDownLeft, LucideAngularModule, Search } from 'lucide-angular';
import { CommandPaletteService, type CommandItem } from './command-palette.service';
import { LanguageService } from './language.service';

interface CommandGroup {
  name: string;
  items: CommandItem[];
}

/**
 * Global ⌘K / Ctrl+K command palette. Mounted once at the app root; every shell
 * pushes its own navigation commands into {@link CommandPaletteService}.
 */
@Component({
  selector: 'wasalha-command-palette',
  imports: [CdkTrapFocus, LucideAngularModule],
  template: `
    @if (palette.open()) {
      <div class="cmd-overlay" (click)="close()">
        <div class="cmd-panel" role="dialog" aria-modal="true" [attr.aria-label]="lang.text('لوحة الأوامر')"
          cdkTrapFocus [cdkTrapFocusAutoCapture]="true"
          (click)="$event.stopPropagation()" (keydown)="onPanelKeydown($event)">
          <div class="cmd-search">
            <lucide-icon class="cmd-search-icon" [img]="icons.Search" [size]="17" aria-hidden="true" />
            <input #searchInput cdkFocusInitial type="text" class="cmd-input" autocomplete="off" spellcheck="false"
              role="combobox" aria-expanded="true" aria-autocomplete="list" aria-controls="command-results"
              [attr.aria-activedescendant]="activeOptionId()"
              [value]="query()" (input)="query.set(searchInput.value)"
              [attr.aria-label]="lang.text('ابحث عن صفحة أو إجراء')"
              [placeholder]="lang.text('ابحث عن صفحة أو إجراء…')" />
            <kbd class="cmd-kbd">ESC</kbd>
          </div>
          <div id="command-results" class="cmd-list" role="listbox" [hidden]="!results().length"
            [attr.aria-label]="lang.text('النتائج')">
            @for (group of groups(); track group.name) {
              <div role="group" [attr.aria-label]="group.name">
                <div class="cmd-group-label" aria-hidden="true">{{ group.name }}</div>
                @for (cmd of group.items; track cmd.id) {
                  <button type="button" role="option" tabindex="-1" [id]="'command-option-' + cmd.id"
                    [attr.aria-selected]="cmd === activeCommand()" (mousedown)="$event.preventDefault()"
                    (click)="run(cmd)" class="cmd-item">
                    <lucide-icon class="cmd-item-icon" [img]="cmd.icon" [size]="17" aria-hidden="true" />
                    <span class="cmd-item-label">{{ cmd.label }}</span>
                    <lucide-icon class="cmd-item-go" [img]="icons.CornerDownLeft" [size]="14" aria-hidden="true" />
                  </button>
                }
              </div>
            }
          </div>
          @if (!results().length) {
            <div class="cmd-empty" role="status">{{ lang.text('مفيش نتائج مطابقة') }}</div>
          }
          <div class="cmd-foot">
            <span class="cmd-hint">
              <kbd class="cmd-kbd"><lucide-icon [img]="icons.ArrowUp" [size]="11" /><lucide-icon [img]="icons.ArrowDown" [size]="11" /></kbd>
              {{ lang.text('تنقّل') }}
            </span>
            <span class="cmd-hint">
              <kbd class="cmd-kbd"><lucide-icon [img]="icons.CornerDownLeft" [size]="11" /></kbd>
              {{ lang.text('فتح') }}
            </span>
          </div>
        </div>
      </div>
    }
  `
})
export class CommandPaletteComponent {
  readonly lang = inject(LanguageService);
  readonly palette = inject(CommandPaletteService);
  readonly icons = { Search, ArrowUp, ArrowDown, CornerDownLeft };

  readonly query = signal('');
  readonly results = computed(() => {
    const query = this.query().trim().toLowerCase();
    return this.palette.commands().filter(cmd => cmd.label.toLowerCase().includes(query));
  });
  readonly activeCommand = linkedSignal<CommandItem | undefined>(() => this.results()[0]);
  readonly activeOptionId = computed(() => {
    const command = this.activeCommand();
    return command ? 'command-option-' + command.id : null;
  });

  /** Keep the sidebar order, but collect commands under their section label. */
  readonly groups = computed<CommandGroup[]>(() => {
    const out: CommandGroup[] = [];
    for (const cmd of this.results()) {
      let group = out.find(candidate => candidate.name === cmd.group);
      if (!group) {
        group = { name: cmd.group, items: [] };
        out.push(group);
      }
      group.items.push(cmd);
    }
    return out;
  });

  @HostListener('document:keydown', ['$event'])
  onKeydown(event: KeyboardEvent) {
    if ((event.metaKey || event.ctrlKey) && !event.altKey && event.key.toLowerCase() === 'k') {
      event.preventDefault();
      if (this.palette.open()) this.close();
      else this.palette.show();
    }
  }

  onPanelKeydown(event: KeyboardEvent) {
    if (event.isComposing) return;

    if (event.key === 'Escape') {
      event.preventDefault();
      this.close();
      return;
    }

    const current = this.activeCommand();
    if (event.key === 'Enter' && current) {
      event.preventDefault();
      this.run(current);
      return;
    }

    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') return;
    event.preventDefault();
    const results = this.results();
    if (!current) return;
    const step = event.key === 'ArrowDown' ? 1 : -1;
    const next = results[(results.indexOf(current) + step + results.length) % results.length];
    this.activeCommand.set(next);
    document.getElementById('command-option-' + next.id)?.scrollIntoView({ block: 'nearest' });
  }

  run(cmd: CommandItem) {
    this.close();
    cmd.run();
  }

  close() {
    this.palette.hide();
    this.query.set('');
    this.activeCommand.set(this.results()[0]);
  }
}
