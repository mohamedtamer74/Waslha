import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Eye, LucideAngularModule, Pencil, Plus, Search, ShieldCheck, Trash2, UserRound, UserRoundPlus } from 'lucide-angular';
import { errorMessage, WasalhaApi } from '../api';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { LanguageService } from '../language.service';
import { Account, AccountKind, accountKinds, AdminApi, Page, ProfileKind, Role, roleName } from './admin-api';
import { AccountEditorComponent } from './account-editor.component';
import { AdminDialogComponent } from './admin-dialog.component';

type Mode = 'view' | 'edit' | 'roles' | 'delete';
interface UserDialog {
  mode: Mode; record: Account; details?: { kind: AccountKind; data: Account }[]; availableRoles?: Role[];
}

const profileDirectories = {
  Merchant: {
    title: 'التجار',
    description: 'أضف حسابات التجار وحدّد مجالات نشاطهم ومحاولات التوصيل والإرجاع المجانية.',
    add: 'إضافة تاجر', details: 'بيانات التاجر',
    empty: 'لا يوجد تجار مضافون.', column: 'محاولات التوصيل المجانية'
  },
  Employee: {
    title: 'موظفو التجار',
    description: 'أضف موظفًا لتاجر وحدّد الأنشطة أو الفروع اللي هيشتغل عليها.',
    add: 'إضافة موظف', details: 'بيانات الموظف',
    empty: 'لا يوجد موظفون مضافون.', column: 'التاجر والأنشطة'
  },
  Delivery: {
    title: 'مندوبو التوصيل',
    description: 'أضف مندوبي التوصيل وحدّد بيانات المركبة ومناطق التغطية ونسبة العمولة وطريقة صرفها.',
    add: 'إضافة مندوب', details: 'بيانات المندوب',
    empty: 'لا يوجد مندوبو توصيل مضافون.', column: 'العمولة'
  }
};

@Component({
  imports: [LucideAngularModule, FormsModule, AdminDialogComponent, AccountEditorComponent, SelectFieldComponent],
  templateUrl: './users.component.html'
})
export class UsersComponent {
  private readonly api = inject(AdminApi);
  readonly auth = inject(WasalhaApi);
  readonly lang = inject(LanguageService);
  readonly fixedKind = inject(ActivatedRoute).snapshot.data['profileKind'] as ProfileKind | undefined;
  readonly directory = this.fixedKind ? profileDirectories[this.fixedKind] : undefined;
  readonly icons = { Eye, Pencil, Plus, Search, ShieldCheck, Trash2, UserRound, UserRoundPlus };
  readonly kinds = accountKinds;
  readonly roleOptions: SelectOption[] = [{ id: '', name: 'كل الأدوار' },
    ...accountKinds.map(kind => ({ id: kind.key as SelectOption['id'], name: kind.name }))];
  readonly roleName = roleName;
  readonly role = signal<AccountKind | ''>(this.fixedKind ?? '');
  readonly name = signal('');
  readonly data = signal<Page<Account> | null>(null);
  readonly loading = signal(false);
  readonly listError = signal('');
  readonly success = signal('');
  readonly error = signal('');
  readonly busy = signal(false);
  readonly opening = signal(false);
  readonly creating = signal(false);
  readonly initialMerchantId = signal<number | null>(null);
  readonly creationKind = computed(() => this.initialMerchantId() === null ? this.role() : 'Employee');
  readonly dialog = signal<UserDialog | null>(null);
  readonly selectedRoles = signal<number[]>([]);
  private requestId = 0;

  constructor() { void this.load(); }

  search(event: Event, value: string) {
    event.preventDefault();
    this.name.set(value.trim());
    void this.load();
  }

  setRole(role: AccountKind | '') {
    this.role.set(role);
    void this.load();
  }

  startCreate(merchantId: number | null = null) {
    this.close();
    this.success.set('');
    this.initialMerchantId.set(merchantId);
    this.creating.set(true);
  }

  deliveryPay(account: Account): string {
    const method = account.deliveryEarningMethod === 0 ? 'المحفظة'
      : account.deliveryEarningMethod === 1 ? 'تسوية حسب الطلب' : 'غير محددة';
    return account.deliveryEarningPerOrder == null ? method : method + ' · ' + account.deliveryEarningPerOrder + '%';
  }

  async load(page = 1) {
    const ticket = ++this.requestId;
    this.loading.set(true);
    this.listError.set('');
    try {
      const result = await this.api.accounts(page, this.role(), this.name());
      if (ticket !== this.requestId) return;
      if (!result.data.length && page > 1) { await this.load(page - 1); return; }
      this.data.set(result);
    } catch (error) {
      if (ticket === this.requestId) {
        this.data.set(null);
        this.listError.set(errorMessage(error));
      }
    } finally {
      if (ticket === this.requestId) this.loading.set(false);
    }
  }

  async open(mode: Mode, item: Account) {
    if (this.opening()) return;
    this.error.set('');
    this.success.set('');
    this.opening.set(true);
    try {
      if (mode === 'delete') {
        this.dialog.set({ mode, record: item });
        return;
      }
      if (this.fixedKind && mode === 'edit') {
        this.dialog.set({ mode, record: item });
        return;
      }
      if (this.fixedKind && mode === 'view') {
        const record = await this.api.account(item.id, this.fixedKind);
        this.dialog.set({ mode, record, details: [{ kind: this.fixedKind, data: record }] });
        return;
      }
      const [record, availableRoles] = await Promise.all([
        this.api.account(item.id),
        mode === 'roles' ? this.api.roles() : Promise.resolve(undefined)
      ]);
      const profiles = accountKinds.filter(kind =>
        ['Merchant', 'Employee', 'Delivery'].includes(kind.key) && record.roles?.some(role => role.name === kind.key));
      const details = mode === 'view'
        ? await Promise.all(profiles.map(async kind => ({ kind: kind.key, data: await this.api.account(item.id, kind.key) })))
        : undefined;
      this.selectedRoles.set(record.roles?.map(role => role.id) ?? []);
      this.dialog.set({ mode, record, availableRoles, details });
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.opening.set(false);
    }
  }

  toggleRole(id: number, checked: boolean) {
    this.selectedRoles.update(items => checked ? [...items, id] : items.filter(item => item !== id));
  }

  close() {
    this.creating.set(false);
    this.initialMerchantId.set(null);
    this.dialog.set(null);
    this.error.set('');
  }

  saved(message: string, resetPage = false) {
    this.close();
    this.success.set(message);
    void this.load(resetPage ? 1 : this.data()?.pageIndex ?? 1);
  }

  async apply(event: Event) {
    event.preventDefault();
    const dialog = this.dialog();
    if (!dialog || this.busy()) return;
    this.error.set('');
    this.busy.set(true);
    try {
      if (dialog.mode === 'delete') {
        await this.api.deleteAccount(dialog.record.id);
        this.saved('تم حذف الحساب.');
      } else if (dialog.mode === 'roles') {
        await this.api.setRoles(dialog.record.id, this.selectedRoles());
        this.saved('تم حفظ أدوار الحساب.');
      }
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}
