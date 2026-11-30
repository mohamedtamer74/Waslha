import { LanguageSwitchComponent } from '../language-switch.component';
import { ThemeSwitchComponent } from '../theme-switch.component';
import { LanguageService } from "../language.service";
import { Component, computed, effect, inject, signal, ViewEncapsulation } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { ActivatedRoute, NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { BriefcaseBusiness, Box, ChartNoAxesColumnIncreasing, ChevronRight, LayoutDashboard, LogOut, LucideAngularModule, MapPin, Menu, ShieldCheck, Store, Tags, Truck, UserRound, Users, Wallet, X } from 'lucide-angular';
import { filter, map } from 'rxjs';
import { WasalhaApi } from '../api';
import { AdminApi } from './admin-api';
import { matchNav, type NavItem, type NavSection, WorkspaceNavComponent } from '../workspace/workspace-nav.component';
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
      <aside class="admin-sidebar" (keydown.escape)="closeMobileMenu(mobileMenuToggle)">
        <div class="admin-sidebar-bar">
          <a class="brand" [routerLink]="accounting ? '/accounting' : '/dashboard'" [attr.aria-label]="lang.text('وصلها')"
            (click)="onNavigate()">
            <span class="brand-icon"><lucide-icon [img]="icons.Box" [size]="21" /></span>
            <span>{{ lang.text('وصلها') }}<span class="brand-period">.</span></span>
          </a>
          <button #mobileMenuToggle class="icon-button admin-mobile-menu-toggle" type="button"
            [attr.aria-label]="mobileMenuOpen() ? lang.text('إغلاق القائمة') : lang.text('فتح القائمة')"
            [attr.aria-expanded]="mobileMenuOpen()" aria-controls="admin-navigation"
            (click)="toggleMobileMenu()">
            <lucide-icon [img]="mobileMenuOpen() ? icons.X : icons.Menu" [size]="22" />
          </button>
        </div>
        <div id="admin-navigation" class="admin-navigation-panel" [class.is-open]="mobileMenuOpen()">
          <wasalha-workspace-nav [sections]="sections" [ariaLabel]="lang.text('أقسام لوحة الإدارة')"
            [storageKey]="accounting ? 'wasalha.nav.accounting' : 'wasalha.nav.admin'" (navigate)="onNavigate()" />
          <button class="admin-nav-link admin-mobile-logout" type="button" [disabled]="leaving()" (click)="signOut()">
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
            <span class="admin-session-name">{{ name() || auth.session()?.username }}</span>
            <wasalha-theme-switch />
            <wasalha-language-switch />
            <wasalha-tour-button />
            <button class="icon-button admin-desktop-logout" type="button" [attr.aria-label]="lang.text('تسجيل الخروج')" [title]="lang.text('تسجيل الخروج')"
              [disabled]="leaving()" (click)="signOut()"><lucide-icon [img]="icons.LogOut" [size]="18" /></button>
          </div>
        </header>
        <main id="main" class="admin-content"><router-outlet /></main>
      </div>
    </div>
  `
})
export class AdminWorkspaceComponent {
  readonly lang = inject(LanguageService);
  readonly auth = inject(WasalhaApi);
  readonly accounting = inject(ActivatedRoute).snapshot.data['accounting'] === true;
  private readonly api = inject(AdminApi);
  private readonly router = inject(Router);
  private readonly url = toSignal(
    this.router.events.pipe(
      filter(event => event instanceof NavigationEnd),
      map(event => (event as NavigationEnd).urlAfterRedirects)
    ),
    { initialValue: this.router.url }
  );
  readonly icons = { Box, ChevronRight, LogOut, Menu, UserRound, X };

  readonly accountLinks: NavItem[] = [
    { path: '/dashboard/users', label: 'المستخدمون', icon: Users },
    { path: '/dashboard/merchants', label: 'التجار', icon: Store },
    { path: '/dashboard/employees', label: 'موظفو التجار', icon: BriefcaseBusiness },
    { path: '/dashboard/deliveries', label: 'مندوبو التوصيل', icon: Truck },
    { path: '/dashboard/roles', label: 'الأدوار', icon: ShieldCheck }
  ];

  readonly sections: NavSection[] = this.accounting ? [
    { id: 'overview', label: 'نظرة عامة', icon: LayoutDashboard, items: [
      { path: '/accounting', label: 'الرئيسية', icon: LayoutDashboard, exact: true }
    ] },
    { id: 'finance', label: 'المالية', icon: Wallet, items: [
      { path: '/accounting/wallets', label: 'المحافظ', icon: Wallet },
      { path: '/accounting/delivery-finance', label: 'التحصيل والتسويات', icon: Truck }
    ] },
    { id: 'reports', label: 'التقارير', icon: ChartNoAxesColumnIncreasing, items: [
      { path: '/accounting/reports', label: 'التقارير المالية', icon: ChartNoAxesColumnIncreasing },
      { path: '/accounting/company-profit', label: 'صافي أرباح التوصيل', icon: BriefcaseBusiness }
    ] }
  ] : [
    { id: 'overview', label: 'نظرة عامة', icon: LayoutDashboard, items: [
      { path: '/dashboard', label: 'الرئيسية', icon: LayoutDashboard, exact: true }
    ] },
    { id: 'orders', label: 'الطلبات', icon: Box, items: [
      { path: '/dashboard/orders', label: 'متابعة الطلبات', icon: Box },
      { path: '/dashboard/dispatch', label: 'توزيع الطلبات', icon: Truck }
    ] },
    { id: 'field', label: 'الميدان', icon: MapPin, items: [
      { path: '/dashboard/locations', label: 'نطاق التوصيل', icon: MapPin },
      { path: '/dashboard/business-fields', label: 'مجالات النشاط', icon: Tags },
      { path: '/dashboard/businesses', label: 'الأنشطة التجارية', icon: Store }
    ] },
    { id: 'accounts', label: 'الحسابات', icon: Users, items: this.accountLinks },
    { id: 'finance', label: 'المالية', icon: Wallet, items: [
      { path: '/dashboard/wallets', label: 'المحافظ', icon: Wallet },
      { path: '/dashboard/delivery-finance', label: 'التحصيل والتسويات', icon: Truck },
      { path: '/dashboard/company-profit', label: 'صافي أرباح التوصيل', icon: BriefcaseBusiness }
    ] },
    { id: 'reports', label: 'التقارير', icon: ChartNoAxesColumnIncreasing, items: [
      { path: '/dashboard/reports', label: 'التقارير التشغيلية', icon: ChartNoAxesColumnIncreasing }
    ] }
  ];

  readonly page = computed(() => {
    const hit = matchNav(this.sections, this.url());
    return {
      icon: hit?.item.icon ?? LayoutDashboard,
      section: hit?.section.label ?? (this.accounting ? 'لوحة المحاسب' : 'لوحة الإدارة'),
      label: hit?.item.label ?? (this.accounting ? 'لوحة المحاسب' : 'لوحة الإدارة')
    };
  });

  readonly name = signal('');
  readonly leaving = signal(false);
  readonly mobileMenuOpen = signal(false);

  private readonly palette = inject(CommandPaletteService);
  private readonly tour = inject(ProductTourService);

  constructor() {
    if (!this.accounting) void this.api.profile().then(profile => this.name.set(profile.name ?? '')).catch(() => {});
    effect(() => this.palette.set(navCommands(this.sections, this.lang, path => this.router.navigateByUrl(path))));
    this.tour.autoStart();
  }

  toggleMobileMenu() {
    this.mobileMenuOpen.update(open => !open);
  }

  onNavigate() {
    if (this.mobileMenuOpen()) this.mobileMenuOpen.set(false);
  }

  closeMobileMenu(toggle: HTMLButtonElement) {
    if (!this.mobileMenuOpen()) return;
    this.mobileMenuOpen.set(false);
    toggle.focus();
  }

  async signOut() {
    this.leaving.set(true);
    await this.auth.signOut();
    await this.router.navigateByUrl('/login', { replaceUrl: true });
  }
}
