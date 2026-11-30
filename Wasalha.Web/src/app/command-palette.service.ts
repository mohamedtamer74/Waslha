import { Injectable, signal } from '@angular/core';
import type { LanguageService } from './language.service';
import type { NavIcon, NavSection } from './workspace/workspace-nav.component';

export interface CommandItem {
  id: string;
  label: string;
  group: string;
  icon: NavIcon;
  run: () => void;
}

/** Flatten the sidebar sections into palette commands with translated labels. */
export function navCommands(sections: NavSection[], lang: LanguageService, go: (path: string) => void): CommandItem[] {
  return sections.flatMap(section => section.items.map(item => ({
    id: item.path,
    label: lang.text(item.label),
    group: lang.text(section.label),
    icon: item.icon,
    run: () => go(item.path)
  })));
}

/**
 * Holds the commands of the currently mounted workspace and the open state so a
 * single palette instance (mounted at the app root) can serve every shell.
 */
@Injectable({ providedIn: 'root' })
export class CommandPaletteService {
  private readonly entries = signal<CommandItem[]>([]);
  private readonly visible = signal(false);

  readonly commands = this.entries.asReadonly();
  readonly open = this.visible.asReadonly();

  set(commands: CommandItem[]) {
    this.entries.set(commands);
  }

  show() {
    this.visible.set(true);
  }

  hide() {
    this.visible.set(false);
  }

  toggle() {
    this.visible.update(value => !value);
  }
}
