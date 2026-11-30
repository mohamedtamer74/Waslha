import { DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Building2, ChevronLeft, Globe2, LucideAngularModule, MapPin, Pencil, Plus, Trash2 } from 'lucide-angular';
import { errorMessage } from '../api';
import { LanguageService } from '../language.service';
import { AdminApi, Location, LocationInput, LocationKind } from './admin-api';
import { AdminDialogComponent } from './admin-dialog.component';

const levels = [
  { kind: 'Governorates', title: 'المحافظات', singular: 'محافظة', icon: Globe2 },
  { kind: 'Cities', title: 'المدن', singular: 'مدينة', icon: Building2 },
  { kind: 'Areas', title: 'المناطق', singular: 'منطقة', icon: MapPin }
] as const;

interface LocationList { items: Location[]; loading: boolean; error: string }
interface Editor { kind: LocationKind; record?: Location; deleting?: boolean }
const emptyList: LocationList = { items: [], loading: false, error: '' };

@Component({
  imports: [DecimalPipe, ReactiveFormsModule, LucideAngularModule, AdminDialogComponent],
  templateUrl: './locations.component.html'
})
export class LocationsComponent {
  readonly lang = inject(LanguageService);
  private readonly api = inject(AdminApi);
  readonly levels = levels;
  readonly icons = { ChevronLeft, Pencil, Plus, Trash2 };
  readonly lists = signal<Record<LocationKind, LocationList>>({
    Governorates: emptyList, Cities: emptyList, Areas: emptyList
  });
  readonly governorate = signal<Location | null>(null);
  readonly city = signal<Location | null>(null);
  readonly editor = signal<Editor | null>(null);
  readonly title = computed(() => {
    const editor = this.editor();
    if (!editor) return '';
    const noun = levels.find(level => level.kind === editor.kind)!.singular;
    const action = editor.deleting ? 'حذف' : editor.record ? 'تعديل' : 'إضافة';
    return this.lang.text(action) + ' ' + this.lang.text(noun);
  });
  readonly busy = signal(false);
  readonly error = signal('');
  readonly success = signal('');
  readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(120)]],
    price: [0, [Validators.required, Validators.min(0), Validators.max(99999999.99)]]
  });
  private readonly latest = { Governorates: 0, Cities: 0, Areas: 0 };

  constructor() { void this.load('Governorates'); }

  parent(kind: LocationKind) {
    return kind === 'Cities' ? this.governorate() : kind === 'Areas' ? this.city() : null;
  }

  active(kind: LocationKind, id: number) {
    return (kind === 'Governorates' ? this.governorate() : this.city())?.id === id && kind !== 'Areas';
  }

  select(kind: 'Governorates' | 'Cities', item: Location) {
    if (this.active(kind, item.id)) return;
    if (kind === 'Governorates') {
      this.governorate.set(item);
      this.city.set(null);
      this.latest.Areas++;
      this.setList('Areas', emptyList);
      void this.load('Cities');
    } else {
      this.city.set(item);
      void this.load('Areas');
    }
  }

  async load(kind: LocationKind) {
    const parent = this.parent(kind);
    if (kind !== 'Governorates' && !parent) return;
    const ticket = ++this.latest[kind];
    this.setList(kind, { ...emptyList, loading: true });
    try {
      const items = await this.api.locations(kind, parent?.id);
      if (ticket !== this.latest[kind]) return;
      this.setList(kind, { ...emptyList, items });
      const selected = kind === 'Governorates' ? this.governorate : kind === 'Cities' ? this.city : undefined;
      const id = selected?.()?.id;
      if (id !== undefined) selected?.set(items.find(item => item.id === id) ?? null);
    } catch (error) {
      if (ticket === this.latest[kind]) this.setList(kind, { ...emptyList, error: errorMessage(error) });
    }
  }

  private setList(kind: LocationKind, value: LocationList) {
    this.lists.update(lists => ({ ...lists, [kind]: value }));
  }

  open(kind: LocationKind, record?: Location, deleting = false) {
    this.error.set('');
    this.success.set('');
    this.form.reset({ name: record?.name ?? '', price: record?.deliveryPrice ?? 0 });
    this.editor.set({ kind, record, deleting });
  }

  async save() {
    const editor = this.editor();
    if (!editor || this.busy()) return;
    const { kind, record, deleting } = editor;
    const { name, price } = this.form.getRawValue();
    const parent = this.parent(kind);
    if (!deleting && (!name.trim() || this.form.invalid || (kind !== 'Governorates' && !parent))) {
      this.error.set('راجع الاسم وسعر التوصيل والاختيار الأب.');
      return;
    }

    this.error.set('');
    this.busy.set(true);
    try {
      if (deleting && record) {
        await this.api.deleteLocation(kind, record.id);
        if (this.active(kind, record.id)) {
          this.city.set(null);
          this.latest.Areas++;
          this.setList('Areas', emptyList);
          if (kind === 'Governorates') {
            this.governorate.set(null);
            this.latest.Cities++;
            this.setList('Cities', emptyList);
          }
        }
      } else {
        const model: LocationInput = { name: name.trim() };
        if (kind === 'Cities') model.governorateId = parent!.id;
        if (kind === 'Areas') { model.cityId = parent!.id; model.deliveryPrice = price; }
        const saved = await this.api.saveLocation(kind, model, record?.id);
        if (!record && saved?.id && kind !== 'Areas') this.select(kind, saved);
      }
      this.editor.set(null);
      this.success.set(deleting ? 'تم الحذف.' : record ? 'تم حفظ التعديل.' : 'تمت الإضافة.');
      await this.load(kind);
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.busy.set(false);
    }
  }
}
