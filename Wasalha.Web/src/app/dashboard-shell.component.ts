import { Component, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { LanguageService } from './language.service';

@Component({
  imports: [RouterOutlet],
  template: '<router-outlet />'
})
export class DashboardShellComponent {
  readonly lang = inject(LanguageService);
}
