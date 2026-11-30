import { Component, computed, inject, signal } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { ChevronLeft, ChevronRight, LucideAngularModule, Pencil, Plus, Search, UserRound } from 'lucide-angular';
import { AccountEditorComponent } from '../admin/account-editor.component';
import type { Account, Page } from '../admin/admin-api';
import { errorMessage, WasalhaApi } from '../api';
import { LanguageService } from '../language.service';
import { MerchantApi } from './merchant-api';

type EmployeeDialog = { account?: Account; businessId?: number };

@Component({
  imports: [LucideAngularModule, AccountEditorComponent],
  templateUrl: './merchant-employees.component.html'
})
export class MerchantEmployeesComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(MerchantApi);
  private readonly route = inject(ActivatedRoute);
  private readonly auth = inject(WasalhaApi);
  readonly canSearch = computed(() => !this.auth.session()?.roles.includes('Admin'));
  readonly icons = { ChevronLeft, ChevronRight, Pencil, Plus, Search, UserRound };
  readonly list = signal<Page<Account> | null>(null);
  readonly query = signal('');
  readonly loading = signal(true);
  readonly error = signal('');
  readonly success = signal('');
  readonly dialog = signal<EmployeeDialog | null>(null);
  private latestRequest = 0;

  constructor() { void this.load(); }

  search(event: Event, name: string) {
    event.preventDefault();
    this.query.set(name.trim());
    this.success.set('');
    void this.load();
  }

  async load(page = 1) {
    const request = ++this.latestRequest;
    this.loading.set(true);
    this.error.set('');
    try {
      const list = await this.api.employees(page, this.query());
      if (request !== this.latestRequest) return;
      if (page > 1 && list.data.length === 0) {
        await this.load(Math.max(1, Math.min(page - 1, list.pagesCount)));
      } else {
        this.list.set(list);
      }
    } catch (error) {
      if (request === this.latestRequest) this.error.set(errorMessage(error));
    } finally {
      if (request === this.latestRequest) this.loading.set(false);
    }
  }

  open(account?: Account) {
    this.success.set('');
    const businessId = Number(this.route.snapshot.queryParamMap.get('businessId'));
    this.dialog.set(account
      ? { account }
      : { businessId: Number.isSafeInteger(businessId) && businessId > 0 ? businessId : undefined });
  }

  saved() {
    const editing = !!this.dialog()?.account;
    this.dialog.set(null);
    this.success.set(editing ? 'تم حفظ بيانات الموظف وإسناداته.' : 'تم إنشاء حساب الموظف.');
    void this.load(editing ? this.list()?.pageIndex ?? 1 : 1);
  }
}
