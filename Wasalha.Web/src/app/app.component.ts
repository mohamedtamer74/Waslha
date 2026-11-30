import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { CommandPaletteComponent } from './command-palette.component';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, CommandPaletteComponent],
  template: `
    <router-outlet />
    <wasalha-command-palette />
  `
})
export class AppComponent {}
