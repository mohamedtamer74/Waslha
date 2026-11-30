import { DOCUMENT } from '@angular/common';
import { afterNextRender, Component, ElementRef, inject, Injector, input, model, OnDestroy, signal, viewChild, ViewEncapsulation } from '@angular/core';
import type { LeafletMouseEvent, Map as LeafletMap, Marker, TileLayer } from 'leaflet';
import { CircleCheck, Crosshair, LocateFixed, LucideAngularModule, MapPin } from 'lucide-angular';
import { LanguageService } from '../language.service';

export interface DeliveryPoint { latitude: number; longitude: number }

const cairo: DeliveryPoint = { latitude: 30.0444, longitude: 31.2357 };
const osmTiles = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const osmAttribution = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';

@Component({
  selector: 'wasalha-delivery-location',
  imports: [LucideAngularModule],
  templateUrl: './delivery-location.component.html',
  styleUrl: './delivery-location.component.css',
  host: { '(keydown.escape)': 'close()' },
  encapsulation: ViewEncapsulation.None
})
export class DeliveryLocationComponent implements OnDestroy {
  readonly point = model<DeliveryPoint | null>(null);
  readonly disabled = input(false);
  readonly open = signal(false);
  readonly draft = signal<DeliveryPoint | null>(null);
  readonly ready = signal(false);
  readonly locating = signal(false);
  readonly locationError = signal('');
  readonly mapError = signal('');
  readonly tileWarning = signal(false);
  readonly mapHasTiles = signal(false);
  readonly icons = { CircleCheck, Crosshair, LocateFixed, MapPin };
  readonly lang = inject(LanguageService);
  private readonly document = inject(DOCUMENT);
  private readonly injector = inject(Injector);
  private readonly canvas = viewChild<ElementRef<HTMLElement>>('canvas');
  private readonly trigger = viewChild<ElementRef<HTMLButtonElement>>('trigger');
  private map?: LeafletMap;
  private marker?: Marker;
  private tiles?: TileLayer;
  private createMarker?: (point: DeliveryPoint) => Marker;
  private generation = 0;
  private locationRequest = 0;

  openPicker() {
    if (this.disabled() || this.open()) return;
    this.draft.set(this.point());
    this.open.set(true);
    this.focusAfterRender(this.canvas);
    afterNextRender(() => void this.loadMap(), { injector: this.injector });
  }

  async loadMap() {
    const request = ++this.generation;
    this.mapError.set('');
    this.tileWarning.set(false);
    try {
      const leaflet = await import('leaflet/dist/leaflet-src.esm.js');
      const host = this.canvas()?.nativeElement;
      if (request !== this.generation || !this.open() || !host) return;
      const point = this.draft() ?? cairo;
      this.map = leaflet.map(host, { zoomControl: false, minZoom: 3, scrollWheelZoom: false, worldCopyJump: true })
        .setView([point.latitude, point.longitude], this.draft() ? 16 : 11);
      leaflet.control.zoom({ position: 'topleft', zoomInTitle: this.lang.text('تكبير الخريطة'), zoomOutTitle: this.lang.text('تصغير الخريطة') }).addTo(this.map);
      this.map.attributionControl.setPrefix(false);
      const mapSource = this.document.querySelector<HTMLMetaElement>('meta[name="wasalha-map-tiles"]')?.content.trim() || osmTiles;
      const customAttribution = this.document.createElement('span');
      customAttribution.textContent = this.document.querySelector<HTMLMetaElement>('meta[name="wasalha-map-attribution"]')?.content || '';
      this.tiles = leaflet.tileLayer(mapSource, {
        maxZoom: 19, attribution: mapSource === osmTiles ? osmAttribution : customAttribution.innerHTML
      });
      this.tiles.on('tileload', () => { this.mapHasTiles.set(true); this.tileWarning.set(false); })
        .on('tileerror', () => { if (!this.mapHasTiles()) this.tileWarning.set(true); })
        .addTo(this.map);
      const icon = leaflet.divIcon({
        className: 'delivery-point-marker', iconSize: [22, 22], iconAnchor: [11, 11]
      });
      this.createMarker = location => leaflet.marker([location.latitude, location.longitude], {
        icon, draggable: true, autoPan: true, title: this.lang.text('دبوس التوصيل، قابل للسحب'), alt: this.lang.text('دبوس التوصيل')
      });
      this.map.on('click', (event: LeafletMouseEvent) => this.pickOnMap(event.latlng.lat, event.latlng.lng));
      this.drawPin();
      this.ready.set(true);
    } catch {
      if (request !== this.generation) return;
      this.removeMap();
      this.mapError.set('تعذّر فتح الخريطة. أعد المحاولة لتحديد نقطة التوصيل.');
    }
  }

  locate() {
    this.locationError.set('');
    if (!navigator.geolocation || !globalThis.isSecureContext) {
      this.locationError.set('تحديد الموقع التلقائي غير متاح هنا. حط الدبوس على الخريطة.');
      return;
    }
    const request = ++this.locationRequest;
    this.locating.set(true);
    navigator.geolocation.getCurrentPosition(({ coords }) => {
      if (request !== this.locationRequest || !this.open()) return;
      this.locating.set(false);
      const point = deliveryPoint(coords.latitude, coords.longitude);
      if (!point) {
        this.locationError.set('تعذّر قراءة الموقع. حط الدبوس على الخريطة.');
        return;
      }
      this.draft.set(point);
      this.map?.setView([point.latitude, point.longitude], 17);
      this.drawPin();
    }, error => {
      if (request !== this.locationRequest || !this.open()) return;
      this.locating.set(false);
      this.locationError.set(error.code === error.PERMISSION_DENIED
        ? 'تحديد موقع الجهاز محتاج إذن. حط الدبوس بنفسك على الخريطة.'
        : 'تعذّر تحديد موقع الجهاز. حط الدبوس بنفسك على الخريطة.');
    }, { enableHighAccuracy: true, maximumAge: 0, timeout: 12000 });
  }

  pickCenter() {
    const center = this.map?.getCenter();
    if (center) this.pickOnMap(center.lat, center.lng);
  }

  retryTiles() {
    this.tileWarning.set(false);
    this.tiles?.redraw();
  }

  confirm() {
    const draft = this.draft();
    if (!draft || this.disabled()) return;
    this.point.set(draft);
    this.close();
  }

  close(restoreFocus = true) {
    if (!this.open()) return;
    ++this.generation;
    ++this.locationRequest;
    this.open.set(false);
    this.locating.set(false);
    this.locationError.set('');
    this.draft.set(null);
    this.removeMap();
    if (restoreFocus) this.focusAfterRender(this.trigger);
  }

  ngOnDestroy() { this.close(false); }

  private pickOnMap(latitude: number, longitude: number) {
    if (this.disabled() || !this.mapHasTiles()) return;
    const normalized = this.map?.wrapLatLng([latitude, longitude]);
    const point = normalized && deliveryPoint(normalized.lat, normalized.lng);
    if (!point) return;
    ++this.locationRequest;
    this.locating.set(false);
    this.locationError.set('');
    this.draft.set(point);
    this.drawPin();
  }

  private drawPin() {
    const point = this.draft();
    if (!this.map || !point || !this.createMarker) return;
    if (this.marker) {
      this.marker.setLatLng([point.latitude, point.longitude]);
      return;
    }
    this.marker = this.createMarker(point).addTo(this.map);
    this.marker.on('dragend', () => {
      const location = this.marker?.getLatLng();
      if (location) this.pickOnMap(location.lat, location.lng);
    });
  }

  private removeMap() {
    this.tiles?.off();
    this.map?.remove();
    this.tiles = undefined;
    this.map = undefined;
    this.marker = undefined;
    this.createMarker = undefined;
    this.ready.set(false);
    this.mapHasTiles.set(false);
  }

  private focusAfterRender(element: () => ElementRef<HTMLElement> | undefined) {
    afterNextRender(() => element()?.nativeElement.focus(), { injector: this.injector });
  }
}

function deliveryPoint(latitude: number, longitude: number): DeliveryPoint | null {
  if (!Number.isFinite(latitude) || Math.abs(latitude) > 90 || !Number.isFinite(longitude) || Math.abs(longitude) > 180) return null;
  return { latitude: Number(latitude.toFixed(6)), longitude: Number(longitude.toFixed(6)) };
}
