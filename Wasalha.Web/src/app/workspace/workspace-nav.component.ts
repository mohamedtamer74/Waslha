import { Component, effect, inject, input, output, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { AutoAnimateDirective } from '../auto-animate.directive';
import { ChevronDown, LucideAngularModule } from 'lucide-angular';
import { filter, map } from 'rxjs';
import { LanguageService } from '../language.service';

/** Shape of a Lucide icon definition (module root does not export the named type). */
export type NavIcon = typeof ChevronDown;

export interface NavItem {
  path: string;
  label: string;
  icon: NavIcon;
  exact?: boolean;
}

export interface NavSection {
  id: string;
  label: string;
  icon: NavIcon;
  items: NavItem[];
}

/** Pick the deepest matching item (and its section) for a given url. */
export function matchNav(sections: NavSection[], url: string) {
  let best: { section: NavSection; item: NavItem } | null = null;
  for (const section of sections) {
    for (const item of section.items) {
      const target = item.path.split('?')[0];
      const hit = item.exact ? url === target : url === target || url.startsWith(target + '/');
      if (hit && (!best || item.path.length > best.item.path.length)) best = { section, item };
    }
  }
  return best;
}

@Component({
  selector: 'wasalha-workspace-nav',
  imports: [AutoAnimateDirective, RouterLink, RouterLinkActive, LucideAngularModule],
  template: `
    <nav [attr.aria-label]="ariaLabel()">
      @for (section of sections(); track section.id) {
        @let open = isOpen(section.id);
        <div class="admin-nav-group" auto-animate [class.has-current]="hasCurrent(section.id)">
          <button type="button" class="admin-nav-toggle" [attr.aria-expanded]="open"
            (click)="toggle(section.id)">
            <lucide-icon [img]="section.icon" [size]="16" />
            <span>{{ lang.text(section.label) }}</span>
            <lucide-icon class="admin-nav-chevron" [img]="chevron" [size]="15" aria-hidden="true" />
          </button>
          @if (open) {
            <div class="admin-nav-submenu">
              @for (item of section.items; track item.path) {
                <a class="admin-nav-link" [routerLink]="item.path" routerLinkActive="current"
                  [routerLinkActiveOptions]="{ exact: !!item.exact }" ariaCurrentWhenActive="page"
                  (click)="navigate.emit()">
                  <lucide-icon [img]="item.icon" [size]="17" aria-hidden="true" />
                  <span>{{ lang.text(item.label) }}</span>
                </a>
              }
            </div>
          }
        </div>
      }
    </nav>
  `
})
export class WorkspaceNavComponent {
  readonly lang = inject(LanguageService);
  private readonly router = inject(Router);

  readonly sections = input.required<NavSection[]>();
  readonly ariaLabel = input('');
  readonly storageKey = input('wasalha.nav');
  readonly navigate = output<void>();

  readonly chevron = ChevronDown;

  private readonly url = toSignal(
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd),
      map(event => (event as NavigationEnd).urlAfterRedirects)
    ),
    { initialValue: this.router.url }
  );

  private readonly openId = signal<string | null>(null);

  constructor() {
    // Accordion: only one section stays open — the one for the current route wins,
    // otherwise fall back to the last opened section, then the first section.
    effect(() => {
      const current = matchNav(this.sections(), this.url())?.section.id;
      this.openId.set(current ?? this.read(this.storageKey()) ?? this.sections()[0]?.id ?? null);
    });
  }

  hasCurrent(sectionId: string) {
    return matchNav(this.sections(), this.url())?.section.id === sectionId;
  }

  isOpen(sectionId: string) {
    return this.openId() === sectionId;
  }

  toggle(sectionId: string) {
    this.openId.update(current => {
      const next = current === sectionId ? null : sectionId;
      this.persist(next);
      return next;
    });
  }

  private read(key: string): string | null {
    try {
      return localStorage.getItem(`${key}.open`);
    } catch {
      return null;
    }
  }

  private persist(value: string | null) {
    try {
      if (value) localStorage.setItem(`${this.storageKey()}.open`, value);
      else localStorage.removeItem(`${this.storageKey()}.open`);
    } catch {
      /* storage unavailable */
    }
  }
}
