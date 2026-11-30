import { Component, inject } from '@angular/core';
import { LucideAngularModule, Search } from 'lucide-angular';
import { CommandPaletteService } from './command-palette.service';
import { LanguageService } from './language.service';

/** Compact topbar button that opens the ⌘K palette. */
@Component({
  selector: 'wasalha-command-trigger',
  imports: [LucideAngularModule],
  template: `
    <button type="button" class="cmd-trigger" (click)="palette.show()">
      <lucide-icon [img]="icons.Search" [size]="15" aria-hidden="true" />
      <span class="cmd-trigger-label">{{ lang.text('بحث سريع') }}</span>
      <kbd class="cmd-kbd">{{ hint }}</kbd>
    </button>
  `
})
export class CommandTriggerComponent {
  readonly lang = inject(LanguageService);
  readonly palette = inject(CommandPaletteService);
  readonly icons = { Search };

  readonly hint = /Mac|iPhone|iPad|iPod/.test(navigator.userAgent) ? '⌘K' : 'Ctrl K';
}
