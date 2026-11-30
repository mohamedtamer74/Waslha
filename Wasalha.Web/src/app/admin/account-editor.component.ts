import { Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule } from '@angular/forms';
import { Choice, errorMessage, WasalhaApi } from '../api';
import { MerchantApi } from '../merchant/merchant-api';
import { Account, AccountKind, accountKinds, AdminApi } from './admin-api';
import { AdminDialogComponent } from './admin-dialog.component';
import { DeliveryAreaPickerComponent } from './delivery-area-picker.component';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { LanguageService } from '../language.service';

const roleCopy: Partial<Record<AccountKind, { add: string; edit: string; submit: string }>> = {
  Merchant: { add: 'إضافة تاجر', edit: 'تعديل حساب التاجر', submit: 'إنشاء حساب التاجر' },
  Employee: { add: 'إضافة موظف تابع لتاجر', edit: 'تعديل حساب الموظف', submit: 'إنشاء حساب الموظف' },
  Delivery: { add: 'إضافة مندوب توصيل', edit: 'تعديل حساب المندوب', submit: 'إنشاء حساب المندوب' }
};

@Component({
  selector: 'wasalha-account-editor',
  imports: [FormsModule, ReactiveFormsModule, AdminDialogComponent, DeliveryAreaPickerComponent, SelectFieldComponent],
  templateUrl: './account-editor.component.html'
})
export class AccountEditorComponent implements OnInit {
  private readonly api = inject(AdminApi);
  private readonly merchantApi = inject(MerchantApi);
  private readonly auth = inject(WasalhaApi);
  readonly lang = inject(LanguageService);
  readonly account = input<Account>();
  readonly initialKind = input<AccountKind | ''>('');
  readonly initialMerchantId = input<number | null>(null);
  readonly fixedKind = input(false);
  readonly merchantMode = input(false);
  readonly initialBusinessId = input<number | null>(null);
  readonly dismissed = output();
  readonly saved = output<void>();
  readonly kinds = accountKinds;
  readonly currentKind = signal<AccountKind>('Admin');
  readonly profileLoading = signal(false);
  private readonly businessesLoading = signal(false);
  readonly loading = computed(() => this.profileLoading() || this.businessesLoading());
  readonly busy = signal(false);
  readonly error = signal('');
  private readonly profileError = signal('');
  private readonly businessesError = signal('');
  readonly loadError = computed(() => this.profileError() || this.businessesError());
  readonly options = signal<Choice[]>([]);
  readonly merchantChoices = signal<Choice[]>([]);
  readonly query = signal('');
  readonly selected = signal<number[]>([]);
  readonly visibleOptions = computed(() => {
    const typed = this.query().trim().toLowerCase();
    return this.options().filter(item => item.name.toLowerCase().includes(typed));
  });
  readonly assignedKinds = computed(() => {
    const account = this.account();
    return accountKinds.filter(kind => account?.roles?.some(role => role.name === kind.key));
  });
  readonly kindOptions = computed<SelectOption[]>(() =>
    (this.account() ? this.assignedKinds() : this.kinds).map(entry => ({ id: entry.key, name: entry.name })));
  readonly merchantFieldOptions = computed<SelectOption[]>(() => [{ id: '', name: 'اختر تاجرًا' },
    ...this.merchantChoices().map(item => ({ id: String(item.id), name: item.name }))]);
  readonly earningOptions: SelectOption[] = [{ id: '0', name: 'إيداع في المحفظة' }, { id: '1', name: 'تسوية حسب الطلب' }];
  private readonly fixedCopy = computed(() => this.fixedKind() || this.merchantMode() ? roleCopy[this.currentKind()] : undefined);
  readonly title = computed(() => this.account() ? this.fixedCopy()?.edit ?? 'تعديل حساب' : this.fixedCopy()?.add ?? 'إضافة مستخدم');
  readonly submitLabel = computed(() => this.account() ? 'حفظ التعديلات' : this.fixedCopy()?.submit ?? 'إنشاء الحساب');
  readonly optionsTitle = computed(() => ({
    Merchant: 'المجالات المسموح للتاجر باستخدامها', Employee: 'الأنشطة المسندة للموظف'
  })[this.currentKind() as 'Merchant' | 'Employee'] ?? '');
  readonly emptyOptions = computed(() => ({
    Merchant: 'لا توجد مجالات نشاط مسجّلة.',
    Employee: 'لا توجد أنشطة مسجّلة لهذا التاجر.'
  })[this.currentKind() as 'Merchant' | 'Employee'] ?? '');
  readonly form = inject(FormBuilder).nonNullable.group({
    name: '', username: '', email: '', phoneNumber: '', password: '', phone2: '',
    earning: '0', amount: '',
    vehicleBrand: '', vehicleModel: '', vehiclePlateNumber: '',
    merchant: '', freeDelivery: '0', freeReturn: '0'
  });
  private loadId = 0;
  private businessesId = 0;

  ngOnInit() {
    const account = this.account();
    if (account) this.patchBaseFields(account);
    if (this.merchantMode()) {
      void this.changeKind('Employee');
      return;
    }
    const profiles = this.assignedKinds();
    const initial = this.initialKind();
    if (this.fixedKind() && initial) {
      void this.changeKind(initial);
      return;
    }
    void this.changeKind(account
      ? profiles.find(kind => kind.key === initial)?.key ??
        profiles.find(kind => ['Merchant', 'Employee', 'Delivery'].includes(kind.key))?.key ?? profiles[0]?.key ?? 'Admin'
      : initial || 'Admin');
  }

  async changeKind(kind: AccountKind) {
    this.currentKind.set(kind);
    this.options.set([]);
    this.query.set('');
    this.merchantChoices.set([]);
    this.selected.set([]);
    this.error.set('');
    this.profileError.set('');
    this.businessesError.set('');
    this.businessesLoading.set(false);
    this.businessesId++;
    const ticket = ++this.loadId;
    this.profileLoading.set(true);
    this.form.patchValue({
      phone2: '', earning: '0', amount: '', vehicleBrand: '',
      vehicleModel: '', vehiclePlateNumber: '', merchant: '', freeDelivery: '0', freeReturn: '0'
    });
    const current = this.account();
    const distinct = ['Merchant', 'Employee', 'Delivery'].includes(kind);
    try {
      const [details, choices, merchants] = await Promise.all([
        current && distinct
          ? this.merchantMode() ? this.merchantApi.employee(current.id) : this.api.account(current.id, kind)
          : Promise.resolve(undefined),
        kind === 'Delivery' ? this.api.locations('Areas') : kind === 'Merchant' ? this.api.businessFields() : Promise.resolve([]),
        kind === 'Employee' && !this.merchantMode() ? this.api.merchants() : Promise.resolve([])
      ]);
      if (ticket !== this.loadId) return;
      if (details && (this.fixedKind() || this.merchantMode())) this.patchBaseFields(details);
      const value = (item: string | number | null | undefined) => item == null ? '' : String(item);
      if (details) this.form.patchValue({
        phone2: value(details.phone2),
        earning: value(details.deliveryEarningMethod ?? 0), amount: value(details.deliveryEarningPerOrder),
        vehicleBrand: value(details.vehicleBrand), vehicleModel: value(details.vehicleModel),
        vehiclePlateNumber: value(details.vehiclePlateNumber),
        freeDelivery: value(details.freeDeliveryRetries ?? 0),
        freeReturn: value(details.freeReturnRetries ?? 0)
      });
      if (kind === 'Delivery') {
        this.options.set(choices.map(item => {
          const area = item as Choice & { cityName?: string };
          return { id: area.id, name: area.cityName ? area.name + ' · ' + area.cityName : area.name };
        }));
        this.selected.set(details?.areaIds ?? []);
      } else if (kind === 'Merchant') {
        this.options.set(choices);
        this.selected.set(details?.businessFieldIds ?? []);
      } else if (kind === 'Employee') {
        const session = this.auth.session();
        const merchantId = (this.merchantMode() ? session?.id
          : current ? details?.merchantId ?? current.merchantId : this.initialMerchantId()) ?? 0;
        const merchantChoices = this.merchantMode()
          ? session ? [{ id: session.id, name: session.username }] : []
          : merchants.map(merchant => ({ id: merchant.id, name: merchant.name || merchant.username }));
        this.merchantChoices.set(merchantChoices);
        this.form.controls.merchant.setValue(merchantId ? String(merchantId) : '');
        void this.selectMerchant(merchantId, details?.businessAssignments?.map(item => item.businessId) ?? [],
          this.merchantMode() && !current ? this.initialBusinessId() : null);
      }
    } catch (error) {
      if (ticket === this.loadId) this.profileError.set(errorMessage(error));
    } finally {
      if (ticket === this.loadId) this.profileLoading.set(false);
    }
  }

  async selectMerchant(id: number, selected: number[] = [], preselected: number | null = null) {
    const ticket = ++this.businessesId;
    this.query.set('');
    this.options.set([]);
    this.selected.set(selected);
    this.error.set('');
    this.businessesError.set('');
    this.businessesLoading.set(!!id);
    if (!id) return;
    try {
      const choices = await (this.merchantMode() ? this.merchantApi.businessChoices() : this.api.businesses(id));
      if (ticket === this.businessesId) {
        this.options.set(choices);
        if (preselected !== null && choices.some(choice => choice.id === preselected))
          this.selected.set([preselected]);
      }
    } catch (error) {
      if (ticket === this.businessesId) this.businessesError.set(errorMessage(error));
    } finally {
      if (ticket === this.businessesId) this.businessesLoading.set(false);
    }
  }

  retryLoad() {
    if (this.profileError()) {
      void this.changeKind(this.currentKind());
    } else {
      void this.selectMerchant(Number(this.form.controls.merchant.value), this.selected(),
        this.merchantMode() && !this.account() ? this.initialBusinessId() : null);
    }
  }

  setOption(id: number, checked: boolean) {
    this.selected.update(items => checked ? [...items, id] : items.filter(item => item !== id));
  }

  async submit() {
    if (this.busy() || this.loading() || this.loadError()) return;
    const form = this.form.getRawValue();
    const edit = !!this.account();
    const kind = this.currentKind();
    const name = form.name.trim(), username = form.username.trim(), email = form.email.trim(), phone = form.phoneNumber.trim();
    if (!name || !username || !phone || ((!edit || form.password) && form.password.length < 8)) {
      this.error.set('أدخل الاسم واسم المستخدم والهاتف. كلمة المرور المطلوبة تتكوّن من ثمانية أحرف على الأقل.');
      return;
    }
    if (email && this.formElementEmailInvalid(email)) {
      this.error.set('راجع صيغة البريد الإلكتروني.');
      return;
    }
    const fields = new FormData();
    fields.set('name', name);
    fields.set('username', username);
    fields.set('phoneNumber', phone);
    if (email) fields.set('email', email);
    if (form.password) fields.set('password', form.password);

    if (kind === 'Merchant') {
      const freeDelivery = numberText(form.freeDelivery), freeReturn = numberText(form.freeReturn);
      const attempts = (value: string) => /^\d+$/.test(value) && Number(value) <= 2147483647;
      if (!attempts(freeDelivery) || !attempts(freeReturn)) {
        this.error.set('أدخل عددًا صحيحًا غير سالب لمحاولات التوصيل والمرتجعات.');
        return;
      }
      fields.set('freeDeliveryRetries', String(Number(freeDelivery)));
      fields.set('freeReturnRetries', String(Number(freeReturn)));
      this.appendIds(fields, 'businessFieldIds');
    } else if (kind === 'Employee') {
      if (!this.merchantChoices().some(merchant => String(merchant.id) === form.merchant)) {
        this.error.set('اختر التاجر الذي يعمل معه الموظف.');
        return;
      }
      fields.set('merchantId', form.merchant);
      this.appendIds(fields, 'businessIds');
    } else if (kind === 'Delivery') {
      if (!form.vehicleBrand.trim() || !form.vehicleModel.trim() || !form.vehiclePlateNumber.trim()) {
        this.error.set('أدخل ماركة المركبة وطرازها ورقم اللوحة.');
        return;
      }
      const amount = numberText(form.amount);
      if ((amount || form.earning === '1') && !/^(?:\d{1,16}(?:\.\d{0,2})?|\.\d{1,2})$/.test(amount)) {
        this.error.set('أدخل نسبة عمولة غير سالبة، مع رقمين عشريين بحد أقصى.');
        return;
      }
      if (form.phone2.trim()) fields.set('phone2', form.phone2.trim());
      fields.set('deliveryEarningMethod', form.earning);
      fields.set('deliveryEarningPerOrder', amount || '0');
      fields.set('vehicleBrand', form.vehicleBrand.trim());
      fields.set('vehicleModel', form.vehicleModel.trim());
      fields.set('vehiclePlateNumber', form.vehiclePlateNumber.trim());
      this.appendIds(fields, 'areaIds');
    }

    this.error.set('');
    this.busy.set(true);
    try {
      await (this.merchantMode() ? this.merchantApi.saveEmployee(fields, edit) : this.api.saveAccount(kind, fields, edit));
      this.saved.emit();
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }

  private appendIds(fields: FormData, name: string) {
    this.selected().forEach(id => fields.append(name, String(id)));
  }

  private patchBaseFields(account: Account) {
    const { name, username, email, phoneNumber } = this.form.controls;
    if (name.pristine && account.name != null) name.setValue(account.name);
    if (username.pristine && account.username != null) username.setValue(account.username);
    if (email.pristine && account.email != null) email.setValue(account.email);
    if (phoneNumber.pristine && account.phoneNumber != null) phoneNumber.setValue(account.phoneNumber);
  }

  private formElementEmailInvalid(email: string) { return !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email); }
}

function numberText(value: string) {
  return value.trim()
    .replace(/[٠-٩]/g, digit => String(digit.charCodeAt(0) - 0x660))
    .replace(/[۰-۹]/g, digit => String(digit.charCodeAt(0) - 0x6f0))
    .replace(/٫/g, '.')
    .replace(/−/g, '-');
}
