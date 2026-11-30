import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, isDevMode, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Box, CircleCheck, ListChecks, LucideAngularModule, MapPin, Plus, ReceiptText, RotateCcw, Trash2, UserRound } from 'lucide-angular';
import { Area, Choice, errorMessage, OrderPayload, WasalhaApi } from './api';
import { DateFieldComponent } from './controls/date-field.component';
import { SelectFieldComponent } from './controls/select-field.component';
import { LanguageService } from './language.service';
import { MerchantApi } from './merchant/merchant-api';

const previewData = {
  governorates: [{ id: 1, name: 'القاهرة' }, { id: 2, name: 'الجيزة' }],
  cities: [[{ id: 11, name: 'مدينة نصر' }, { id: 12, name: 'القاهرة الجديدة' }], [{ id: 21, name: 'الدقي' }]],
  areas: [
    { id: 101, city: 11, name: 'الحي السابع', deliveryPrice: 35 },
    { id: 102, city: 11, name: 'الحي الثامن', deliveryPrice: 40 },
    { id: 121, city: 12, name: 'التجمع الخامس', deliveryPrice: 55 },
    { id: 211, city: 21, name: 'ميدان الدقي', deliveryPrice: 45 }
  ]
};

function phoneNumber(value: string) {
  return value.trim().replace(/[٠-٩۰-۹]/g, digit => String(digit.charCodeAt(0) & 15))
    .replace(/[\s().-]/g, '');
}

@Component({
  imports: [RouterLink, ReactiveFormsModule, LucideAngularModule, DateFieldComponent, SelectFieldComponent],
  templateUrl: './orders.component.html',
  styleUrl: './orders.component.css'
})
export class OrdersComponent {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly merchantApi = inject(MerchantApi);
  readonly merchantOrder = this.route.snapshot.data['merchantOrder'] === true;
  readonly employeeOrder = this.route.snapshot.data['employeeOrder'] === true;
  readonly api = inject(WasalhaApi);
  readonly lang = inject(LanguageService);
  readonly preview = signal(false);
  readonly loading = signal(false);
  readonly locationLoading = signal(false);
  readonly sending = signal(false);
  readonly error = signal('');
  readonly loadError = signal('');
  readonly previewReason = signal('');
  readonly confirmation = signal('');
  readonly governorates = signal<Choice[]>([]);
  readonly cities = signal<Choice[]>([]);
  readonly areas = signal<Area[]>([]);
  readonly businesses = signal<Choice[]>([]);
  readonly paymentMethods = signal<Choice[]>([]);
  readonly icons = { Box, CircleCheck, ListChecks, MapPin, Plus, ReceiptText, RotateCcw, Trash2, UserRound };
  readonly sensitivities = ['عادي', 'هش', 'قابل للكسر', 'قابل للتلف'].map((name, id) => ({ id, name }));
  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    phone: ['', Validators.required], governorate: [0, Validators.min(1)], city: [0, Validators.min(1)],
    areaId: [0, Validators.min(1)], date: ['', Validators.required], time: ['10:00', Validators.required],
    price: this.fb.control<number | null>(0, [Validators.min(0), Validators.max(99999999.99)]),
    businessId: [0],
    paymentMethod: this.fb.control<number | null>(null),
    items: this.fb.array([this.newItem()])
  });
  private generation = 0;
  private locationGeneration = 0;
  private explicitPreview = false;

  constructor() {
    const destroyRef = inject(DestroyRef);
    this.route.queryParamMap.pipe(takeUntilDestroyed(destroyRef)).subscribe(params => {
      this.explicitPreview = !this.merchantOrder && params.get('preview') === '1';
      this.reset();
      void this.load();
    });
    destroyRef.onDestroy(() => { this.generation++; this.locationGeneration++; });
  }

  get items() { return this.form.controls.items; }
  get selectedArea() { return this.areas().find(area => area.id === this.form.controls.areaId.value); }
  get subtotal() { return this.form.controls.price.value ?? 0; }
  get cashDue() {
    const deliveryPrice = this.selectedArea?.deliveryPrice;
    if (deliveryPrice === undefined) return null;
    if (!this.merchantOrder) return this.subtotal + deliveryPrice;
    switch (this.form.controls.paymentMethod.value) {
      case 0: return 0;
      case 1: return this.subtotal + deliveryPrice;
      case 2: return deliveryPrice;
      default: return null;
    }
  }
  get itemCount() { return this.items.controls.reduce((count, row) => count + (Number(row.value.quantity) || 0), 0); }
  private readonly currency = new Intl.NumberFormat('ar-EG', { minimumFractionDigits: 2, maximumFractionDigits: 2 });
  money(value: number) { return this.currency.format(value) + ' ' + this.lang.text('ج.م'); }

  private newItem() {
    return this.fb.nonNullable.group({
      itemType: ['', [Validators.required, Validators.maxLength(120)]],
      quantity: this.fb.control<number | null>(1, [Validators.required, Validators.min(1), Validators.max(9999), Validators.pattern(/^\d+$/)]),
      sensitivity: [0]
    });
  }

  addItem() { if (this.items.length < 25) this.items.push(this.newItem()); }
  removeItem(index: number) {
    if (this.items.length > 1) this.items.removeAt(index);
  }

  reset() {
    this.locationGeneration++;
    this.form.reset({ time: '10:00', price: 0, businessId: this.form.controls.businessId.value });
    this.items.clear(); this.addItem();
    this.cities.set([]); this.areas.set([]); this.locationLoading.set(false);
    this.error.set(''); this.confirmation.set('');
  }

  async load() {
    const run = ++this.generation;
    this.locationGeneration++;
    this.form.patchValue({ governorate: 0, city: 0, areaId: 0 });
    this.cities.set([]);
    this.areas.set([]);
    this.locationLoading.set(false);
    this.preview.set(this.explicitPreview);
    this.previewReason.set('');
    this.loadError.set('');
    this.error.set('');
    this.confirmation.set('');
    this.governorates.set([]);
    this.loading.set(true);
    try {
      const [governorates, businesses, methods] = await Promise.all([
        this.explicitPreview ? previewData.governorates
          : this.merchantOrder ? this.merchantApi.deliveryLocations('Governorates/GetAll') : this.api.governorates(),
        this.employeeOrder ? this.merchantApi.employeeOrderChoices() : this.merchantOrder ? this.merchantApi.businessChoices() : [],
        this.merchantOrder ? this.api.paymentMethods() : []
      ]);
      if (run !== this.generation) return;
      this.governorates.set(governorates);
      this.businesses.set(businesses);
      this.paymentMethods.set(methods);
      const requestedBusiness = Number(this.route.snapshot.queryParamMap.get('businessId'));
      this.form.controls.businessId.setValue(businesses.some(business => business.id === requestedBusiness)
        ? requestedBusiness : businesses.length === 1 ? businesses[0].id : 0);
    } catch (error) {
      if (run !== this.generation) return;
      const status = error instanceof HttpErrorResponse ? error.status : null;
      if (!this.merchantOrder && isDevMode() && status !== null && [0, 404, 502, 503, 504].includes(status)) {
        this.preview.set(true);
        this.previewReason.set(status === 404
          ? 'نسخة الخادم الشغّالة حاليًا لا تدعم الطلبات العامة. النموذج متاح للمعاينة.'
          : 'الاتصال بالخادم غير متاح حاليًا. النموذج متاح للمعاينة.');
        this.governorates.set(previewData.governorates);
      } else {
        this.loadError.set(status === 404 ? 'تعذّر تحميل خيارات الطلب من الخادم.' : errorMessage(error));
      }
    } finally {
      if (run === this.generation) this.loading.set(false);
    }
  }

  async changeGovernorate() {
    const governorate = this.form.controls.governorate.value;
    const run = ++this.locationGeneration;
    this.form.patchValue({ city: 0, areaId: 0 });
    this.cities.set([]); this.areas.set([]);
    this.error.set('');
    this.locationLoading.set(!!governorate);
    if (!governorate) return;
    try {
      const cities = this.preview() ? (previewData.cities[governorate - 1] ?? []) : await (this.merchantOrder
        ? this.merchantApi.deliveryLocations(`Cities/GetAllCitiesByGovernorateId/${governorate}`) : this.api.cities(governorate));
      if (run === this.locationGeneration) this.cities.set(cities);
    } catch (error) {
      if (run === this.locationGeneration) this.error.set(errorMessage(error));
    } finally {
      if (run === this.locationGeneration) this.locationLoading.set(false);
    }
  }

  async changeCity() {
    const city = this.form.controls.city.value;
    const run = ++this.locationGeneration;
    this.form.controls.areaId.setValue(0); this.areas.set([]);
    this.error.set('');
    this.locationLoading.set(!!city);
    if (!city) return;
    try {
      const areas = this.preview() ? previewData.areas.filter(area => area.city === city) : await (this.merchantOrder
        ? this.merchantApi.deliveryLocations<Area>(`Areas/GetAllAreasByCityId/${city}`) : this.api.areas(city));
      if (run === this.locationGeneration) this.areas.set(areas);
    } catch (error) {
      if (run === this.locationGeneration) this.error.set(errorMessage(error));
    } finally {
      if (run === this.locationGeneration) this.locationLoading.set(false);
    }
  }

  async submit() {
    if (this.loading() || this.loadError() || this.locationLoading() || this.sending() || this.confirmation()) return;
    this.error.set('');
    this.form.markAllAsTouched();
    const value = this.form.getRawValue();
    const { businessId, paymentMethod } = value;
    if (this.merchantOrder && (paymentMethod === null || !this.paymentMethods().some(method => method.id === paymentMethod)
      || !this.businesses().some(business => business.id === businessId))) {
      this.error.set('اختر النشاط وطريقة الدفع.');
      return;
    }
    if (this.form.invalid || !value.name.trim() || value.items.some(item => !item.itemType.trim()) || !this.selectedArea) {
      this.error.set('راجع الحقول المطلوبة، واكتب بيانات كل بند.');
      return;
    }
    const phone = phoneNumber(value.phone);
    if (!/^\+?\d{7,15}$/.test(phone)) {
      this.error.set('اكتب رقم تليفون صحيح من ٧ إلى ١٥ رقم.');
      return;
    }
    const payload: OrderPayload = {
      areaId: value.areaId, customerName: value.name.trim(), customerPhone: phone,
      orderPrice: Number((value.price ?? 0).toFixed(2)),
      scheduledDeliveryDate: value.date + 'T' + value.time + ':00',
      items: value.items.map(item => ({ itemType: item.itemType.trim(), quantity: item.quantity!, sensitivity: item.sensitivity }))
    };
    this.sending.set(true);
    try {
      if (this.merchantOrder && paymentMethod !== null) {
        await this.merchantApi.createOrder({ ...payload, businessId, paymentMethod });
        this.confirmation.set('تم إنشاء الطلب وهو في انتظار إسناد مندوب من الإدارة.');
      } else {
        this.confirmation.set(this.preview() ? 'اكتمل الطلب التجريبي. لم يتم إرساله للخادم.' : await this.api.createOrder(payload));
      }
    } catch (error) { this.error.set(errorMessage(error)); }
    finally { this.sending.set(false); }
  }
}
