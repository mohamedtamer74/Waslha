import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { Router } from '@angular/router';
import {
  Box, Check, Clock3, LocateFixed, LogOut, LucideAngularModule, MapPin, Navigation, Phone, Truck, X
} from 'lucide-angular';
import { errorMessage, WasalhaApi } from '../api';
import { LanguageService } from '../language.service';
import { LanguageSwitchComponent } from '../language-switch.component';
import { ThemeSwitchComponent } from '../theme-switch.component';
import { CourierApi, CourierJob, CourierState, DispatchOffer } from './courier-api';

const pollInterval = 8000;
const positionInterval = 25000;
const egyptianPounds = new Intl.NumberFormat('ar-EG', { style: 'currency', currency: 'EGP' });

@Component({
  imports: [LanguageSwitchComponent, ThemeSwitchComponent, LucideAngularModule],
  templateUrl: './courier-workspace.component.html',
  styleUrl: './courier-workspace.component.css'
})
export class CourierWorkspaceComponent implements OnInit, OnDestroy {
  private readonly api = inject(CourierApi);
  private readonly auth = inject(WasalhaApi);
  private readonly router = inject(Router);
  readonly lang = inject(LanguageService);

  readonly icons = { Box, Check, Clock3, LocateFixed, LogOut, MapPin, Navigation, Phone, Truck, X };
  readonly state = signal<CourierState | null>(null);
  readonly job = signal<CourierJob | null>(null);
  readonly offer = signal<DispatchOffer | null>(null);
  readonly sharing = signal(false);
  readonly dutyBusy = signal(false);
  readonly offerBusy = signal(false);
  readonly signingOut = signal(false);
  readonly dutyError = signal('');
  readonly inboxError = signal('');
  readonly actionError = signal('');
  readonly notice = signal('');
  readonly loadedInbox = signal(false);
  readonly deliveryConfirmationId = signal<number | null>(null);
  readonly lastPositionUpdate = signal('');
  private readonly now = signal(Date.now());
  readonly secondsRemaining = computed(() => {
    const offer = this.offer();
    const end = offer ? Date.parse(offer.expiresAt) : NaN;
    return Number.isFinite(end) ? Math.max(0, Math.ceil((end - this.now()) / 1000)) : 0;
  });
  readonly dutyStatus = computed(() => {
    if (!this.state()) return 'جارٍ تحميل حالة الاستقبال…';
    if (this.sharing()) {
      if (this.dutyError()) return 'في انتظار تحديث الموقع';
      return this.job() ? 'طلب قيد التوصيل' : 'متاح لاستقبال الطلبات';
    }
    return this.state()?.available ? 'مشاركة الموقع متوقفة' : 'الاستقبال متوقف';
  });
  private pollTimer?: ReturnType<typeof setTimeout>;
  private positionTimer?: ReturnType<typeof setTimeout>;
  private clockTimer?: ReturnType<typeof setInterval>;
  private positionVersion = 0;
  private inboxVersion = 0;
  private destroyed = false;

  ngOnInit() {
    void this.loadState();
    void this.refreshInbox();
    this.clockTimer = setInterval(() => this.now.set(Date.now()), 1000);
  }

  ngOnDestroy() {
    this.destroyed = true;
    clearTimeout(this.pollTimer);
    clearInterval(this.clockTimer);
    const wasSharing = this.sharing();
    this.stopSharing();
    if (wasSharing) void this.api.availability(false).catch(() => undefined);
  }

  async loadState() {
    this.dutyBusy.set(true);
    this.dutyError.set('');
    try {
      this.state.set(await this.api.state());
    } catch (error) {
      this.dutyError.set(errorMessage(error));
    } finally {
      this.dutyBusy.set(false);
    }
  }

  async startDuty() {
    if (this.dutyBusy() || this.signingOut()) return;
    this.dutyBusy.set(true);
    this.dutyError.set('');
    const version = ++this.positionVersion;
    let enabled = false;
    try {
      const position = await readPosition();
      if (this.destroyed || version !== this.positionVersion) return;
      await this.api.availability(true);
      enabled = true;
      if (this.destroyed || version !== this.positionVersion) return;
      await this.api.position(position);
      if (this.destroyed || version !== this.positionVersion) return;
      this.state.set({ available: true, ...position });
      this.sharing.set(true);
      this.recordPositionUpdate();
      this.schedulePositionUpdate(version);
      void this.refreshInbox();
    } catch (error) {
      if (!this.destroyed) this.dutyError.set(errorMessage(error));
    } finally {
      if (enabled && !this.sharing()) {
        try {
          await this.api.availability(false);
          this.state.update(state => ({ ...state, available: false }));
        } catch {
          this.state.update(state => ({ ...state, available: true }));
        }
      }
      this.dutyBusy.set(false);
    }
  }

  async endDuty() {
    if (this.dutyBusy() || this.signingOut()) return;
    this.dutyBusy.set(true);
    this.dutyError.set('');
    this.stopSharing();
    try {
      await this.api.availability(false);
      this.state.update(state => ({ ...state, available: false }));
    } catch (error) {
      this.dutyError.set(errorMessage(error));
    } finally {
      this.dutyBusy.set(false);
    }
  }

  async refreshInbox() {
    clearTimeout(this.pollTimer);
    if (this.destroyed || this.signingOut()) return;
    const version = ++this.inboxVersion;
    try {
      const [job, offer] = await Promise.all([this.api.job(), this.api.offer()]);
      if (this.destroyed || version !== this.inboxVersion) return;
      this.job.set(job);
      this.offer.set(job ? null : offer);
      this.now.set(Date.now());
      this.loadedInbox.set(true);
      this.inboxError.set('');
    } catch (error) {
      if (this.destroyed || version !== this.inboxVersion) return;
      this.inboxError.set(errorMessage(error));
    } finally {
      if (!this.destroyed && !this.signingOut() && version === this.inboxVersion) {
        this.pollTimer = setTimeout(() => void this.refreshInbox(), pollInterval);
      }
    }
  }

  async respond(accepted: boolean) {
    const offer = this.offer();
    if (!offer || !this.secondsRemaining() || this.offerBusy() || this.signingOut()) return;
    await this.submitDispatchChange(() => this.api.answer(offer.id, accepted), () => {
      this.offer.set(null);
      this.notice.set(accepted ? 'تم قبول الطلب.' : 'تم رفض العرض.');
    });
  }

  showDeliveryConfirmation(orderId: number) {
    this.actionError.set('');
    this.deliveryConfirmationId.set(orderId);
  }

  async complete(orderId: number) {
    if (this.job()?.orderId !== orderId || this.deliveryConfirmationId() !== orderId ||
        this.offerBusy() || this.signingOut()) return;
    await this.submitDispatchChange(() => this.api.complete(orderId), () => {
      this.job.set(null);
      this.deliveryConfirmationId.set(null);
      this.notice.set('تم تسجيل توصيل الطلب.');
    });
  }

  private async submitDispatchChange(operation: () => Promise<void>, onSuccess: () => void) {
    this.offerBusy.set(true);
    this.actionError.set('');
    this.notice.set('');
    clearTimeout(this.pollTimer);
    this.inboxVersion++;
    try {
      await operation();
      onSuccess();
    } catch (error) {
      this.actionError.set(errorMessage(error));
    } finally {
      await this.refreshInbox();
      this.offerBusy.set(false);
    }
  }

  async signOut() {
    if (this.signingOut() || this.dutyBusy() || this.offerBusy()) return;
    this.signingOut.set(true);
    const shouldStopDuty = this.sharing() || this.state()?.available !== false;
    this.stopSharing();
    clearTimeout(this.pollTimer);
    try {
      if (shouldStopDuty) await this.api.availability(false).catch(() => undefined);
      await this.auth.signOutCourier();
    } finally {
      await this.router.navigateByUrl('/courier/login', { replaceUrl: true });
    }
  }

  directions(latitude: number, longitude: number): string {
    const destination = encodeURIComponent(latitude + ',' + longitude);
    return 'https://www.google.com/maps/dir/?api=1&destination=' + destination;
  }

  phoneHref(phone: string): string {
    return 'tel:' + phone.replace(/[^+\d]/g, '');
  }

  formatCash(amount: number): string { return egyptianPounds.format(amount); }

  private schedulePositionUpdate(version: number) {
    this.positionTimer = setTimeout(() => void this.updateSharedPosition(version), positionInterval);
  }

  private async updateSharedPosition(version: number) {
    try {
      const position = await readPosition();
      if (!this.sharing() || version !== this.positionVersion || this.destroyed) return;
      await this.api.position(position);
      if (!this.sharing() || version !== this.positionVersion || this.destroyed) return;
      this.recordPositionUpdate();
      this.dutyError.set('');
    } catch (error) {
      if (version !== this.positionVersion || this.destroyed) return;
      this.dutyError.set(errorMessage(error));
      if (error instanceof LocationPermissionError) {
        await this.stopAfterPermissionLoss();
        return;
      }
      if (error instanceof HttpErrorResponse && error.status === 409) {
        this.stopSharing();
        this.state.update(state => ({ ...state, available: false }));
        return;
      }
    }
    if (this.sharing() && version === this.positionVersion && !this.destroyed) this.schedulePositionUpdate(version);
  }

  private async stopAfterPermissionLoss() {
    this.stopSharing();
    this.dutyBusy.set(true);
    try {
      await this.api.availability(false);
      this.state.update(state => ({ ...state, available: false }));
    } catch {
      this.dutyError.set('إذن الموقع متوقف. تعذّر تحديث حالة الاستقبال، حاول إيقافها مرة أخرى.');
    } finally {
      this.dutyBusy.set(false);
    }
  }

  private stopSharing() {
    this.positionVersion++;
    this.sharing.set(false);
    clearTimeout(this.positionTimer);
  }

  private recordPositionUpdate() {
    this.lastPositionUpdate.set(new Intl.DateTimeFormat('ar-EG', {
      hour: 'numeric', minute: '2-digit'
    }).format(new Date()));
  }
}

class LocationPermissionError extends Error {}

function readPosition(): Promise<{ latitude: number; longitude: number }> {
  return new Promise((resolve, reject) => {
    if (!navigator.geolocation) {
      reject(new LocationPermissionError('تحديد الموقع غير متاح في المتصفح. افتح الصفحة من اتصال آمن وفعّل الموقع.'));
      return;
    }
    navigator.geolocation.getCurrentPosition(
      ({ coords }) => resolve({ latitude: coords.latitude, longitude: coords.longitude }),
      error => reject(error.code === error.PERMISSION_DENIED
        ? new LocationPermissionError('فعّل إذن الموقع للمتصفح عشان تبدأ استقبال الطلبات.')
        : new Error('تعذّر تحديد موقعك. حاول مرة تانية بعد التأكد إن الموقع شغّال.')),
      { enableHighAccuracy: true, timeout: 12000, maximumAge: 10000 }
    );
  });
}
