import { Component, computed, inject, input, OnInit, output, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AdminApi, type Account } from '../admin/admin-api';
import { AdminDialogComponent } from '../admin/admin-dialog.component';
import { errorMessage, WasalhaApi, type Choice } from '../api';
import { SelectFieldComponent, type SelectOption } from '../controls/select-field.component';
import { LanguageService } from '../language.service';
import { MerchantApi, type Business } from './merchant-api';

@Component({
  selector: 'wasalha-business-editor',
  imports: [AdminDialogComponent, ReactiveFormsModule, SelectFieldComponent],
  templateUrl: './business-editor.component.html',
  styles: `
    details { grid-column: 1 / -1; border: 1px solid var(--line-strong); border-radius: var(--radius-sm); padding: 10px 12px; }
    summary { cursor: pointer; }
    .business-option-grid { margin-block-start: 12px; }
    textarea {
      min-height: 95px; resize: vertical; width: 100%; padding: 9px 12px; border-radius: var(--radius-sm);
      background: var(--inset); color: var(--paper); border: 1px solid var(--line-strong); font: inherit;
    }
    textarea:focus-visible { outline: 1px solid var(--focus); outline-offset: 3px; }
  `
})
export class BusinessEditorComponent implements OnInit {
  private readonly api = inject(MerchantApi);
  private readonly auth = inject(WasalhaApi);
  private readonly adminApi = inject(AdminApi);
  readonly lang = inject(LanguageService);
  readonly initial = input<Business>();
  readonly admin = input(false);
  readonly saved = output<string>();
  readonly dismissed = output<void>();
  readonly busy = signal(false);
  readonly starting = signal(true);
  readonly regionBusy = signal(false);
  readonly error = signal('');
  readonly loadError = signal('');
  readonly regionError = signal('');
  readonly fields = signal<Choice[]>([]);
  readonly merchants = signal<Account[]>([]);
  readonly governorates = signal<Choice[]>([]);
  readonly cities = signal<Choice[]>([]);
  readonly areas = signal<Choice[]>([]);
  readonly merchantOptions = computed<SelectOption[]>(() => [{ id: null, name: 'اختر التاجر' },
    ...this.merchants().map(item => ({ id: item.id, name: (item.name || item.username) + ' (' + item.username + ')' }))]);
  readonly businessFieldOptions = computed<SelectOption[]>(() => [{ id: null, name: 'اختر مجال النشاط' }, ...this.fields()]);
  readonly governorateOptions = computed<SelectOption[]>(() => [{ id: null, name: 'اختر المحافظة' }, ...this.governorates()]);
  readonly cityOptions = computed<SelectOption[]>(() => [{ id: null, name: 'اختر المدينة' }, ...this.cities()]);
  readonly areaOptions = computed<SelectOption[]>(() => [{ id: null, name: 'اختر المنطقة' }, ...this.areas()]);
  private latestRegion = 0;

  private readonly formBuilder = inject(FormBuilder);
  readonly form = this.formBuilder.group({
    name: this.formBuilder.nonNullable.control('', [Validators.required, Validators.maxLength(120)]),
    businessFieldId: this.formBuilder.control<number | null>(null, Validators.required),
    merchantId: this.formBuilder.control<number | null>(null),
    governorateId: this.formBuilder.control<number | null>(null, Validators.required),
    cityId: this.formBuilder.control<number | null>(null),
    areaId: this.formBuilder.control<number | null>(null),
    latitude: this.formBuilder.control<number | null>(null, [Validators.min(-90), Validators.max(90)]),
    longitude: this.formBuilder.control<number | null>(null, [Validators.min(-180), Validators.max(180)]),
    media: this.formBuilder.nonNullable.control('')
  });

  ngOnInit() {
    const business = this.initial();
    if (business) {
      this.form.patchValue({
        name: business.name,
        businessFieldId: business.businessFieldId,
        governorateId: business.governorateId,
        cityId: business.cityId ?? null,
        areaId: business.areaId ?? null,
        latitude: business.latitude ?? null,
        longitude: business.longitude ?? null,
        media: (business.mediaLinks ?? []).join('\n')
      });
    }
    void this.loadChoices();
  }

  async loadChoices() {
    this.starting.set(true);
    this.loadError.set('');
    try {
      const isAdmin = this.admin();
      const [fields, governorates, merchants] = await Promise.all([
        isAdmin ? this.adminApi.businessFields() : this.api.fieldChoices(),
        isAdmin ? this.adminApi.locations('Governorates') : this.auth.governorates(),
        isAdmin && !this.initial() ? this.adminApi.merchants() : Promise.resolve([])
      ]);
      const original = this.initial();
      this.fields.set(original && !fields.some(field => field.id === original.businessFieldId)
        ? [...fields, { id: original.businessFieldId, name: original.businessFieldName || this.lang.text('المجال الحالي') }]
        : fields);
      this.governorates.set(governorates);
      this.merchants.set(merchants);
      await this.loadRegion();
    } catch (error) {
      this.loadError.set(errorMessage(error));
    } finally {
      this.starting.set(false);
    }
  }

  changeGovernorate() {
    this.form.patchValue({ cityId: null, areaId: null });
    this.cities.set([]);
    this.areas.set([]);
    void this.loadRegion();
  }

  changeCity() {
    this.form.patchValue({ areaId: null });
    this.areas.set([]);
    void this.loadRegion(true);
  }

  async loadRegion(keepCities = false) {
    const request = ++this.latestRegion;
    const { governorateId, cityId } = this.form.getRawValue();
    this.regionError.set('');
    if (governorateId === null) {
      this.regionBusy.set(false);
      return;
    }

    this.regionBusy.set(true);
    try {
      const isAdmin = this.admin();
      const [cities, areas] = await Promise.all([
        keepCities ? Promise.resolve(this.cities())
          : isAdmin ? this.adminApi.locations('Cities', governorateId) : this.auth.cities(governorateId),
        cityId === null ? Promise.resolve([])
          : isAdmin ? this.adminApi.locations('Areas', cityId) : this.auth.areas(cityId)
      ]);
      if (request !== this.latestRegion) return;
      this.cities.set(cities);
      this.areas.set(areas);
    } catch (error) {
      if (request === this.latestRegion) this.regionError.set(errorMessage(error));
    } finally {
      if (request === this.latestRegion) this.regionBusy.set(false);
    }
  }

  async submit() {
    if (this.busy() || this.starting() || this.regionBusy() || this.loadError() || this.regionError()) return;
    this.form.markAllAsTouched();
    const { name, businessFieldId, merchantId: selectedMerchant, governorateId, cityId, areaId, latitude, longitude, media } = this.form.getRawValue();
    const original = this.initial();
    const merchantId = this.admin() ? original?.merchantId ?? selectedMerchant : this.auth.session()?.id;
    if (this.admin() && !merchantId) {
      this.error.set('اختر التاجر صاحب النشاط.');
      return;
    }
    if (this.form.controls.name.invalid || !name.trim() || !businessFieldId || !governorateId || !merchantId) {
      this.error.set('راجع اسم النشاط والمجال والمحافظة.');
      return;
    }
    const changingCoordinates = !original || this.form.controls.latitude.dirty || this.form.controls.longitude.dirty;
    if (changingCoordinates && ((latitude === null) !== (longitude === null)
      || this.form.controls.latitude.invalid || this.form.controls.longitude.invalid)) {
      this.error.set('اكتب إحداثيات صحيحة لخط العرض والطول معًا، أو سيبهما فارغين.');
      return;
    }
    const mediaLinks = this.form.controls.media.pristine && original
      ? (original.mediaLinks ?? [])
      : media.split('\n').map(link => link.trim()).filter(Boolean);
    this.busy.set(true);
    this.error.set('');
    try {
      await this.api.saveBusiness({
        name: name.trim(), businessFieldId, merchantId, governorateId, cityId,
        areaId, latitude, longitude, mediaLinks
      }, original?.id, this.admin());
      this.saved.emit(original ? 'تم حفظ تعديلات النشاط.' : 'تم إضافة النشاط.');
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}
