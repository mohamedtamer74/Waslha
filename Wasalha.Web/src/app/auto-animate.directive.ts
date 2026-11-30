import { Directive, ElementRef, effect, inject, input } from '@angular/core';
import autoAnimate, { type AutoAnimateOptions } from '@formkit/auto-animate';

/**
 * Angular wrapper around FormKit AutoAnimate.
 * The upstream `@formkit/auto-animate/angular` entry is not compiled with ngc,
 * so Angular AOT cannot treat it as a directive — this local, ngc-compiled
 * directive exposes the same `[auto-animate]` selector.
 */
@Directive({ selector: '[auto-animate]', standalone: true })
export class AutoAnimateDirective {
  readonly options = input<Partial<AutoAnimateOptions>>({});

  constructor() {
    const element = inject<ElementRef<HTMLElement>>(ElementRef);
    let controller: ReturnType<typeof autoAnimate> | undefined;
    effect(() => {
      controller?.disable();
      controller = autoAnimate(element.nativeElement, this.options());
    });
  }
}
