import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { LucideAngularModule, ShieldCheck } from 'lucide-angular';
import { errorMessage } from '../api';
import { LanguageService } from '../language.service';
import { accountKinds, AdminApi, Role, roleName } from './admin-api';

@Component({
  imports: [RouterLink, LucideAngularModule],
  template: `
    <header class="admin-heading">
      <div><h1>{{ lang.text('الأدوار') }}</h1><p>{{ lang.text('أدوار النظام المتاحة لحسابات وصلها.') }}</p></div>
      <a class="button secondary" routerLink="/dashboard/users">{{ lang.text('إدارة أدوار المستخدمين') }}</a>
    </header>
    <section class="admin-panel" [attr.aria-label]="lang.text('أدوار النظام')">
      @if (loading()) {
        <p class="admin-empty" role="status">{{ lang.text('جارٍ تحميل الأدوار…') }}</p>
      } @else if (error()) {
        <div class="admin-empty" role="alert"><p>{{ lang.text(error()) }}</p><button type="button" class="button text compact" (click)="load()">{{ lang.text('إعادة المحاولة') }}</button></div>
      } @else if (roles().length) {
        <div class="admin-table-scroll">
          <table class="admin-table">
            <thead><tr><th scope="col">{{ lang.text('الدور') }}</th><th scope="col">{{ lang.text('الاستخدام') }}</th></tr></thead>
            <tbody>
              @for (entry of roles(); track entry.id) {
                <tr><td><div class="admin-person"><span class="admin-avatar"><lucide-icon [img]="icon" [size]="16" /></span>
                  <strong>{{ lang.text(roleName(entry.name)) }}</strong></div></td>
                  <td class="admin-role-desc">{{ lang.text(description(entry.name)) }}</td></tr>
              }
            </tbody>
          </table>
        </div>
      } @else { <p class="admin-empty">{{ lang.text('لا توجد أدوار متاحة.') }}</p> }
    </section>
  `
})
export class RolesComponent {
  private readonly api = inject(AdminApi);
  readonly lang = inject(LanguageService);
  readonly icon = ShieldCheck;
  readonly roles = signal<Role[]>([]);
  readonly loading = signal(false);
  readonly error = signal('');
  readonly roleName = roleName;

  constructor() { void this.load(); }

  description(name: string) { return accountKinds.find(kind => kind.key === name)?.description ?? '—'; }

  async load() {
    this.error.set('');
    this.loading.set(true);
    try { this.roles.set(await this.api.roles()); }
    catch (error) { this.error.set(errorMessage(error)); }
    finally { this.loading.set(false); }
  }
}
