import { AfterViewInit, Component, ElementRef, inject, input, output, viewChild } from '@angular/core';
import { LucideAngularModule, X } from 'lucide-angular';
import { LanguageService } from '../language.service';

@Component({
  selector: 'wasalha-admin-dialog',
  imports: [LucideAngularModule],
  template: `
    <dialog #dialog class="admin-dialog" aria-labelledby="admin-dialog-title" (cancel)="cancel($event)">
      <header class="admin-dialog-head">
        <h2 id="admin-dialog-title">{{ title() }}</h2>
        <button class="icon-button" type="button" [attr.aria-label]="lang.text('إغلاق')" [disabled]="busy()" (click)="dismissed.emit()">
          <lucide-icon [img]="closeIcon" [size]="19" />
        </button>
      </header>
      <div class="admin-dialog-content"><ng-content /></div>
    </dialog>
  `
})
export class AdminDialogComponent implements AfterViewInit {
  readonly lang = inject(LanguageService);
  readonly title = input.required<string>();
  readonly busy = input(false);
  readonly dismissed = output();
  readonly closeIcon = X;
  private readonly dialog = viewChild.required<ElementRef<HTMLDialogElement>>('dialog');

  ngAfterViewInit() { this.dialog().nativeElement.showModal(); }

  cancel(event: Event) {
    event.preventDefault();
    if (!this.busy()) this.dismissed.emit();
  }
}
