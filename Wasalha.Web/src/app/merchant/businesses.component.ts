import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { ChevronLeft, ChevronRight, Eye, LucideAngularModule, Pencil, Plus, Search, Store, Trash2 } from 'lucide-angular';
import type { Page } from '../admin/admin-api';
import { AdminDialogComponent } from '../admin/admin-dialog.component';
import { errorMessage } from '../api';
import { LanguageService } from '../language.service';
import { BusinessEditorComponent } from './business-editor.component';
import { MerchantApi, type Business } from './merchant-api';

type Dialog = { mode: 'create' } | { mode: 'view' | 'edit' | 'delete'; business: Business };

@Component({
  imports: [RouterLink, LucideAngularModule, AdminDialogComponent, BusinessEditorComponent],
  templateUrl: './businesses.component.html',
  styles: `
    .business-empty a { display: inline-flex; margin-block-start: 8px; }
    .business-location { display: grid; gap: 2px; }
    .business-media { grid-column: 1 / -1; }
    .business-media ul { margin-block: 4px 0; padding-inline-start: 18px; }
    .business-employees { grid-column: 1 / -1; }
  `
})
export class BusinessesComponent {
  private readonly api = inject(MerchantApi);
  readonly lang = inject(LanguageService);
  readonly admin = inject(ActivatedRoute).snapshot.data['manageAllBusinesses'] === true;
  readonly icons = { ChevronLeft, ChevronRight, Eye, Pencil, Plus, Search, Store, Trash2 };
  readonly list = signal<Page<Business> | null>(null);
  readonly query = signal('');
  readonly loading = signal(true);
  readonly rowBusy = signal(false);
  readonly saving = signal(false);
  readonly error = signal('');
  readonly dialogError = signal('');
  readonly success = signal('');
  readonly dialog = signal<Dialog | null>(null);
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
      const list = await this.api.businesses(page, this.query(), this.admin);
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

  create() {
    this.success.set('');
    this.error.set('');
    this.dialog.set({ mode: 'create' });
  }

  async openBusiness(mode: 'view' | 'edit', business: Business) {
    if (this.rowBusy()) return;
    this.rowBusy.set(true);
    this.error.set('');
    this.success.set('');
    try {
      this.dialog.set({ mode, business: await this.api.business(business.id, this.admin) });
    } catch (error) {
      this.error.set(errorMessage(error));
    } finally {
      this.rowBusy.set(false);
    }
  }

  confirmDelete(business: Business) {
    this.success.set('');
    this.dialogError.set('');
    this.dialog.set({ mode: 'delete', business });
  }

  saved(message: string) {
    const page = this.dialog()?.mode === 'create' ? 1 : (this.list()?.pageIndex ?? 1);
    this.dialog.set(null);
    this.success.set(message);
    void this.load(page);
  }

  async deleteBusiness(business: Business) {
    if (this.saving()) return;
    this.saving.set(true);
    this.dialogError.set('');
    try {
      await this.api.deleteBusiness(business.id, this.admin);
      this.saved('تم حذف النشاط.');
    } catch (error) {
      this.dialogError.set(errorMessage(error));
    } finally {
      this.saving.set(false);
    }
  }
}
