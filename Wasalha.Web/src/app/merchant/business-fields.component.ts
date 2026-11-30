import { Component, inject, signal } from '@angular/core';
import { FormControl, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ChevronLeft, ChevronRight, LayoutGrid, LucideAngularModule, Pencil, Plus, Search, Trash2 } from 'lucide-angular';
import type { Page } from '../admin/admin-api';
import { AdminDialogComponent } from '../admin/admin-dialog.component';
import { errorMessage, type Choice } from '../api';
import { LanguageService } from '../language.service';
import { MerchantApi } from './merchant-api';

type FieldDialog = { mode: 'create' } | { mode: 'edit' | 'delete'; field: Choice };

@Component({
  imports: [ReactiveFormsModule, RouterLink, LucideAngularModule, AdminDialogComponent],
  templateUrl: './business-fields.component.html'
})
export class BusinessFieldsComponent {
  private readonly api = inject(MerchantApi);
  readonly lang = inject(LanguageService);
  readonly admin = inject(ActivatedRoute).snapshot.data['manageBusinessFields'] === true;
  readonly icons = { ChevronLeft, ChevronRight, LayoutGrid, Pencil, Plus, Search, Trash2 };
  readonly list = signal<Page<Choice> | null>(null);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly query = signal('');
  readonly success = signal('');
  readonly error = signal('');
  readonly dialogError = signal('');
  readonly dialog = signal<FieldDialog | null>(null);
  readonly name = new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(120)] });
  private latestPage = 0;

  constructor() { void this.load(); }

  search(event: Event, name: string) {
    event.preventDefault();
    this.query.set(name.trim());
    void this.load();
  }

  async load(page = 1) {
    const request = ++this.latestPage;
    this.loading.set(true);
    this.error.set('');
    try {
      const list = await this.api.fieldPage(page, this.query(), this.admin);
      if (request !== this.latestPage) return;
      if (page > 1 && list.data.length === 0) {
        await this.load(Math.max(1, Math.min(page - 1, list.pagesCount)));
      } else {
        this.list.set(list);
      }
    } catch (error) {
      if (request === this.latestPage) this.error.set(errorMessage(error));
    } finally {
      if (request === this.latestPage) this.loading.set(false);
    }
  }

  open(dialog: FieldDialog) {
    if (!this.admin) return;
    this.success.set('');
    this.dialogError.set('');
    this.name.reset(dialog.mode === 'create' ? '' : dialog.field.name);
    this.dialog.set(dialog);
  }

  async save(event: Event, dialog: FieldDialog) {
    event.preventDefault();
    if (this.saving() || !this.admin) return;
    const trimmed = this.name.value.trim();
    if (dialog.mode !== 'delete' && (!trimmed || this.name.invalid)) {
      this.dialogError.set('اكتب اسمًا صالحًا لمجال النشاط.');
      return;
    }
    this.saving.set(true);
    this.dialogError.set('');
    try {
      if (dialog.mode === 'delete') {
        await this.api.deleteField(dialog.field.id);
        this.success.set('تم حذف المجال.');
      } else {
        await this.api.saveField(trimmed, dialog.mode === 'edit' ? dialog.field.id : undefined);
        this.success.set(dialog.mode === 'edit' ? 'تم حفظ تعديلات المجال.' : 'تم إضافة المجال.');
      }
      this.dialog.set(null);
      await this.load(dialog.mode === 'create' ? 1 : (this.list()?.pageIndex ?? 1));
    } catch (error) {
      this.dialogError.set(errorMessage(error));
    } finally {
      this.saving.set(false);
    }
  }
}
