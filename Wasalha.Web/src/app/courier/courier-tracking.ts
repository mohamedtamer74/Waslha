import { DOCUMENT } from '@angular/common';
import { DestroyRef, inject, Injectable, signal } from '@angular/core';
import { errorMessage } from '../api';
import { LanguageService } from '../language.service';
import { CourierApi, type Position } from './courier-api';

const updateInterval = 10_000;

@Injectable()
export class CourierTracking {
  private readonly api = inject(CourierApi);
  private readonly document = inject(DOCUMENT);
  private readonly lang = inject(LanguageService);
  readonly permission = signal<'checking' | PermissionState | 'unsupported'>('checking');
  readonly point = signal<Position | null>(null);
  readonly lastSaved = signal<Date | null>(null);
  readonly error = signal('');
  private permissionStatus?: PermissionStatus;
  private timer?: ReturnType<typeof setTimeout>;
  private active = true;
  private busy = false;

  constructor() {
    this.document.addEventListener('visibilitychange', this.visibilityChanged);
    inject(DestroyRef).onDestroy(() => {
      this.stop();
      this.document.removeEventListener('visibilitychange', this.visibilityChanged);
      this.permissionStatus?.removeEventListener('change', this.permissionChanged);
    });
    void this.checkPermission();
  }

  private async checkPermission() {
    if (!globalThis.isSecureContext || !navigator.geolocation) {
      this.permission.set('unsupported');
      return;
    }
    try {
      this.permissionStatus = await navigator.permissions.query({ name: 'geolocation' });
      if (!this.active) return;
      this.permissionStatus.addEventListener('change', this.permissionChanged);
      this.permissionChanged();
    } catch {
      if (this.active) this.permission.set('prompt');
    }
  }

  private readonly permissionChanged = () => {
    if (!this.active || !this.permissionStatus) return;
    const state = this.permissionStatus.state;
    this.permission.set(state);
    this.error.set('');
    if (state === 'granted') this.requestLocation();
    else clearTimeout(this.timer);
  };

  private readonly visibilityChanged = () => {
    clearTimeout(this.timer);
    if (this.permission() === 'granted' && !this.document.hidden) this.requestLocation();
  };

  requestLocation() {
    if (!this.active || this.busy || this.document.hidden || !navigator.geolocation) return;
    clearTimeout(this.timer);
    this.busy = true;
    this.error.set('');
    const started = Date.now();
    navigator.geolocation.getCurrentPosition(
      position => void this.save(position.coords, started),
      error => {
        if (!this.active) return;
        if (error.code === error.PERMISSION_DENIED) this.permission.set('denied');
        else this.error.set(this.lang.text('تعذّرت قراءة موقعك. هنحاول تلقائيًا لما الإذن يكون متاح.'));
        this.finish(started);
      },
      { enableHighAccuracy: true, maximumAge: 0, timeout: 8_000 }
    );
  }

  private async save({ latitude, longitude }: GeolocationCoordinates, started: number) {
    try {
      if (!this.active) return;
      this.permission.set('granted');
      if (this.document.hidden) return;
      this.point.set({ latitude, longitude });
      await this.api.updateLocation({ latitude, longitude });
      if (this.active) this.lastSaved.set(new Date());
    } catch (error) {
      if (this.active) this.error.set(errorMessage(error));
    } finally {
      this.finish(started);
    }
  }

  private finish(started: number) {
    this.busy = false;
    if (!this.active || this.permission() !== 'granted' || this.document.hidden) return;
    this.timer = setTimeout(() => this.requestLocation(), Math.max(0, updateInterval - (Date.now() - started)));
  }

  stop() {
    this.active = false;
    clearTimeout(this.timer);
  }
}
