import { LanguageSwitchComponent } from '../language-switch.component';
import { LanguageService } from "../language.service";
import { Component, effect, inject, signal, ViewEncapsulation } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { Box, LayoutDashboard, LogOut, LucideAngularModule, MapPin, Menu, Package, RotateCcw, Wallet, X } from 'lucide-angular';
import { AdminDialogComponent } from '../admin/admin-dialog.component';
import { WasalhaApi } from '../api';
import { SortableTablesDirective } from '../table-enhancer.directive';
import { CommandPaletteService, navCommands } from '../command-palette.service';
import { CommandTriggerComponent } from '../command-trigger.component';
import type { NavSection } from '../workspace/workspace-nav.component';
import { CourierTracking } from './courier-tracking';

@Component({
  imports: [LanguageSwitchComponent, SortableTablesDirective, CommandTriggerComponent, RouterLink, RouterLinkActive, RouterOutlet, LucideAngularModule, AdminDialogComponent],
  providers: [CourierTracking],
  styleUrls: ['../../admin.css', '../../admin-tables.css', '../../admin-dialog.css'],
  encapsulation: ViewEncapsulation.None,
  templateUrl: './courier-dashboard.component.html'
})
export class CourierDashboardComponent {
  readonly lang = inject(LanguageService);
  private readonly auth = inject(WasalhaApi);
  private readonly router = inject(Router);
  readonly tracking = inject(CourierTracking);
  readonly icons = { Box, LayoutDashboard, LogOut, MapPin, Menu, Package, RotateCcw, Wallet, X };
  readonly permissionDialog = signal(false);
  readonly menuOpen = signal(false);
  readonly signingOut = signal(false);

  private readonly palette = inject(CommandPaletteService);

  private readonly sections: NavSection[] = [
    { id: 'courier', label: 'لوحة المندوب', icon: LayoutDashboard, items: [
      { path: '/courier', label: 'الرئيسية', icon: LayoutDashboard, exact: true },
      { path: '/courier/location', label: 'موقعي', icon: MapPin },
      { path: '/courier/orders', label: 'طلباتي', icon: Package },
      { path: '/courier/returns', label: 'المرتجعات', icon: RotateCcw },
      { path: '/courier/finance', label: 'أرباحي والتحصيل', icon: Wallet }
    ] }
  ];

  constructor() {
    effect(() => {
      if (this.tracking.permission() === 'prompt') this.permissionDialog.set(true);
    });
    effect(() => this.palette.set(navCommands(this.sections, this.lang, path => this.router.navigateByUrl(path))));
  }

  enableLocation() {
    this.permissionDialog.set(false);
    this.tracking.requestLocation();
  }

  async signOut() {
    if (this.signingOut()) return;
    this.signingOut.set(true);
    this.tracking.stop();
    await this.auth.signOutCourier();
    await this.router.navigateByUrl('/login', { replaceUrl: true });
  }
}
