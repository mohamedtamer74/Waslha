import { LanguageSwitchComponent } from './language-switch.component';
import { ThemeSwitchComponent } from './theme-switch.component';
import { Component, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { Box, LucideAngularModule } from 'lucide-angular';
import { LanguageService } from './language.service';

@Component({
  imports: [LanguageSwitchComponent, ThemeSwitchComponent, RouterOutlet, RouterLink, LucideAngularModule],
  template: `
    <div class="frame">
      <header class="topbar">
        <div class="top-inner">
          <a routerLink="/" class="brand" [attr.aria-label]="lang.text('وصلها')">
            <span class="brand-icon"><lucide-icon [img]="box" [size]="21" /></span>
            <span>{{ lang.text('وصلها') }}<span class="brand-period">.</span></span>
          </a>
          <div class="top-actions">
            <wasalha-theme-switch />
            <wasalha-language-switch />
          </div>
        </div>
      </header>
      <main id="main"><router-outlet /></main>
    </div>
  `
})
export class CustomerShellComponent {
  readonly lang = inject(LanguageService);
  readonly box = Box;
}
