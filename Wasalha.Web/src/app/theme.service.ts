import { DOCUMENT } from '@angular/common';
import { inject, Injectable, signal } from '@angular/core';

export type Theme = 'dark' | 'light';

const storageKey = 'wasalha.theme';

@Injectable({ providedIn: 'root' })
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  readonly theme = signal<Theme>('dark');

  constructor() {
    this.theme.set(this.resolve());
    this.apply();
  }

  toggle() {
    this.theme.update(value => (value === 'dark' ? 'light' : 'dark'));
    this.apply();
    try { localStorage.setItem(storageKey, this.theme()); } catch { /* Storage may be unavailable. */ }
  }

  /** The inline bootstrap script in index.html resolves the pre-paint theme. */
  private resolve(): Theme {
    const applied = this.document.documentElement.dataset['theme'];
    if (applied === 'light' || applied === 'dark') return applied;
    try {
      const stored = localStorage.getItem(storageKey);
      if (stored === 'light' || stored === 'dark') return stored;
    } catch { /* Storage may be unavailable. */ }
    return 'dark';
  }

  private apply() {
    const theme = this.theme();
    this.document.documentElement.dataset['theme'] = theme;
    this.document.querySelector('meta[name="theme-color"]')
      ?.setAttribute('content', theme === 'light' ? '#ffffff' : '#000000');
  }
}
