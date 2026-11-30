import { LanguageSwitchComponent } from '../language-switch.component';
import { ThemeSwitchComponent } from '../theme-switch.component';
import { LanguageService } from "../language.service";
import { Component, computed, effect, inject, signal, ViewEncapsulation } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { Box, ChartNoAxesColumnIncreasing, ChevronRight, LayoutDashboard, LayoutGrid, LogOut, LucideAngularModule, Menu, PackagePlus, RotateCcw, Settings2, Store, UserRound, Users, Wallet, X } from 'lucide-angular';
import { filter, map } from 'rxjs';
import { WasalhaApi } from '../api';
import { matchNav, type NavSection, WorkspaceNavComponent } from '../workspace/workspace-nav.component';
import { SortableTablesDirective } from '../table-enhancer.directive';
import { CommandPaletteService, navCommands } from '../command-palette.service';
import { CommandTriggerComponent } from '../command-trigger.component';
import { TourButtonComponent } from '../tour-button.component';
import { ProductTourService } from '../product-tour.service';

@Component({
  imports: [LanguageSwitchComponent, ThemeSwitchComponent, SortableTablesDirective, WorkspaceNavComponent, CommandTriggerComponent, TourButtonComponent, RouterLink, RouterOutlet, LucideAngularModule],
  styleUrls: ['../../admin.css', '../../admin-locations.css', '../../admin-tables.css', '../../admin-dialog.css'],
  encapsulation: ViewEncapsulation.None,
  template: `
    <div class="admin-workspace" wasalha-tables>
      <aside class="admin-sidebar" (keydown.escape)="closeMenu(menuToggle)">
        <div class="admin-sidebar-bar">
          <a class="brand" [routerLink]="employee ? '/employee' : '/merchant'" [attr.aria-label]="lang.text('وصلها')"
            (click)="onNavigate()">
            <span class="brand-icon"><lucide-icon [img]="icons.Box" [size]="21" /></span>
            <span>{{ lang.text('وصلها') }}<span class="brand-period">.</span></span>
          </a>
          <button #menuToggle class="icon-button admin-mobile-menu-toggle" type="button"
            [attr.aria-label]="menuOpen() ? lang.text('إغلاق القائمة') : lang.text('فتح القائمة')"
            [attr.aria-expanded]="menuOpen()" aria-controls="merchant-navigation"
            (click)="toggleMenu()"><lucide-icon [img]="menuOpen() ? icons.X : icons.Menu" [size]="22" /></button>
        </div>
        <div id="merchant-navigation" class="admin-navigation-panel" [class.is-open]="menuOpen()">
          <wasalha-workspace-nav [sections]="sections" [ariaLabel]="lang.text('أقسام لوحة التاجر')"
            [storageKey]="employee ? 'wasalha.nav.employee' : 'wasalha.nav.merchant'" (navigate)="onNavigate()" />
          <button type="button" class="admin-nav-link admin-mobile-logout" [disabled]="leaving()" (click)="signOut()">
            <lucide-icon [img]="icons.LogOut" [size]="18" />
            {{ leaving() ? lang.text('جارٍ تسجيل الخروج…') : lang.text('تسجيل الخروج') }}
          </button>
        </div>
      </aside>
      <div class="admin-main">
        <header class="admin-top">
          <div class="admin-top-lead">
            <span class="admin-top-icon"><lucide-icon [img]="page().icon" [size]="17" /></span>
            <nav class="admin-crumbs" [attr.aria-label]="lang.text('مسار التنقل')">
              <span class="admin-crumb-section">{{ lang.text(page().section) }}</span>
              <lucide-icon class="admin-crumb-sep" [img]="icons.ChevronRight" [size]="13" />
              <strong class="admin-crumb-current">{{ lang.text(page().label) }}</strong>
            </nav>
          </div>
          <div class="admin-session">
            <wasalha-command-trigger />
            <span class="admin-avatar"><lucide-icon [img]="icons.UserRound" [size]="17" /></span>
            <span class="admin-session-name">{{ auth.session()?.username }}</span>
            <wasalha-theme-switch />
            <wasalha-language-switch />
            <wasalha-tour-button />
            <button type="button" class="icon-button admin-desktop-logout" [attr.aria-label]="lang.text('تسجيل الخروج')"
              [disabled]="leaving()" (click)="signOut()"><lucide-icon [img]="icons.LogOut" [size]="18" /></button>
          </div>
        </header>
        <main id="main" class="admin-content"><router-outlet /></main>
      </div>
    </div>
  `
})
export class MerchantWorkspaceComponent {
  readonly lang = inject(LanguageService);
  readonly auth = inject(WasalhaApi);
  readonly employee = inject(ActivatedRoute).snapshot.data['employee'] === true;
  private readonly router = inject(Router);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd),
      map(event => (event as NavigationEnd).urlAfterRedirects)
    ),
    { initialValue: this.router.url }
  );
  readonly icons = { Box, ChevronRight, LogOut, Menu, UserRound, X };

  readonly sections: NavSection[] = this.employee ? [
    { id: 'overview', label: 'نظرة عامة', icon: LayoutDashboard, items: [
      { path: '/employee', label: 'الرئيسية', icon: LayoutDashboard, exact: true }
    ] },
    { id: 'orders', label: 'الطلبات', icon: Box, items: [
      { path: '/employee/orders', label: 'الطلبات', icon: Box, exact: true },
      { path: '/employee/orders/new', label: 'إنشاء طلب', icon: PackagePlus },
      { path: '/employee/returns', label: 'المرتجعات', icon: RotateCcw }
    ] },
    { id: 'reports', label: 'التقارير', icon: ChartNoAxesColumnIncreasing, items: [
      { path: '/employee/reports', label: 'التقارير', icon: ChartNoAxesColumnIncreasing }
    ] }
  ] : [
    { id: 'overview', label: 'نظرة عامة', icon: LayoutDashboard, items: [
      { path: '/merchant', label: 'الرئيسية', icon: LayoutDashboard, exact: true }
    ] },
    { id: 'orders', label: 'الطلبات', icon: Box, items: [
      { path: '/merchant/orders', label: 'الطلبات', icon: Box, exact: true },
      { path: '/merchant/orders/new', label: 'إنشاء طلب', icon: PackagePlus },
      { path: '/merchant/returns', label: 'المرتجعات', icon: RotateCcw }
    ] },
    { id: 'finance', label: 'المالية', icon: Wallet, items: [
      { path: '/merchant/finance', label: 'الحساب المالي', icon: Wallet }
    ] },
    { id: 'reports', label: 'التقارير', icon: ChartNoAxesColumnIncreasing, items: [
      { path: '/merchant/reports', label: 'التقارير', icon: ChartNoAxesColumnIncreasing }
    ] },
    { id: 'settings', label: 'الإعدادات', icon: Settings2, items: [
      { path: '/merchant/businesses', label: 'الأنشطة التجارية', icon: Store },
      { path: '/merchant/fields', label: 'مجالات النشاط', icon: LayoutGrid },
      { path: '/merchant/employees', label: 'الموظفون', icon: Users }
    ] }
  ];

  readonly page = computed(() => {
    const hit = matchNav(this.sections, this.url());
    const fallback = this.employee ? 'لوحة موظف التاجر' : 'لوحة التاجر';
    return {
      icon: hit?.item.icon ?? LayoutDashboard,
      section: hit?.section.label ?? fallback,
      label: hit?.item.label ?? fallback
    };
  });

  readonly menuOpen = signal(false);
  readonly leaving = signal(false);

  private readonly palette = inject(CommandPaletteService);
  private readonly tour = inject(ProductTourService);

  constructor() {
    effect(() => this.palette.set(navCommands(this.sections, this.lang, path => this.router.navigateByUrl(path))));
    this.tour.autoStart();
  }

  toggleMenu() { this.menuOpen.update(value => !value); }

  onNavigate() {
    if (this.menuOpen()) this.menuOpen.set(false);
  }

  closeMenu(toggle: HTMLButtonElement) {
    if (!this.menuOpen()) return;
    this.menuOpen.set(false);
    toggle.focus();
  }

  async signOut() {
    if (this.leaving()) return;
    this.leaving.set(true);
    await this.auth.signOut();
    await this.router.navigateByUrl('/login', { replaceUrl: true });
  }
}
