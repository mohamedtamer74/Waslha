import { Component, inject } from '@angular/core';
import { Globe, LucideAngularModule } from 'lucide-angular';
import { LanguageService } from './language.service';

@Component({
  selector: 'wasalha-language-switch',
  imports: [LucideAngularModule],
  template: `
    <button type="button" (click)="lang.toggle()" [attr.title]="lang.language() === 'ar' ? 'Switch to English' : 'التبديل إلى العربية'">
      <lucide-icon [img]="globe" [size]="16" aria-hidden="true" />
      <span [attr.lang]="lang.language() === 'ar' ? 'en' : 'ar'">
        {{ lang.language() === 'ar' ? 'English' : 'العربية' }}
      </span>
    </button>
  `
})
export class LanguageSwitchComponent {
  readonly lang = inject(LanguageService);
  readonly globe = Globe;
}
