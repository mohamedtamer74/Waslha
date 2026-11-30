import { Component, inject } from '@angular/core';
import { LucideAngularModule, Moon, Sun } from 'lucide-angular';
import { LanguageService } from './language.service';
import { ThemeService } from './theme.service';

@Component({
  selector: 'wasalha-theme-switch',
  imports: [LucideAngularModule],
  template: `
    <button type="button" (click)="theme.toggle()"
      [attr.title]="theme.theme() === 'dark' ? lang.text('الوضع الفاتح') : lang.text('الوضع الداكن')"
      [attr.aria-label]="theme.theme() === 'dark' ? lang.text('تفعيل الوضع الفاتح') : lang.text('تفعيل الوضع الداكن')">
      <lucide-icon [img]="theme.theme() === 'dark' ? sun : moon" [size]="16" aria-hidden="true" />
    </button>
  `
})
export class ThemeSwitchComponent {
  readonly theme = inject(ThemeService);
  readonly lang = inject(LanguageService);
  readonly sun = Sun;
  readonly moon = Moon;
}
