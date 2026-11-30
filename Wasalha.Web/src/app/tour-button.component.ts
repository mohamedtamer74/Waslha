import { Component, inject } from '@angular/core';
import { CircleHelp, LucideAngularModule } from 'lucide-angular';
import { LanguageService } from './language.service';
import { ProductTourService } from './product-tour.service';

/** Topbar button that (re)starts the guided product tour. */
@Component({
  selector: 'wasalha-tour-button',
  imports: [LucideAngularModule],
  template: `
    <button type="button" class="icon-button tour-trigger" [attr.aria-label]="lang.text('جولة تعريفية')"
      [title]="lang.text('جولة تعريفية')" (click)="tour.start()">
      <lucide-icon [img]="icons.CircleHelp" [size]="18" />
    </button>
  `
})
export class TourButtonComponent {
  readonly lang = inject(LanguageService);
  readonly tour = inject(ProductTourService);
  readonly icons = { CircleHelp };
}
