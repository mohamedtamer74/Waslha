import { DatePipe, DOCUMENT } from '@angular/common';
import { afterNextRender, Component, DestroyRef, effect, ElementRef, inject, signal, viewChild, ViewEncapsulation } from '@angular/core';
import type { CircleMarker, Map as LeafletMap } from 'leaflet';
import { LanguageService } from '../language.service';
import { CourierTracking } from './courier-tracking';

const osmTiles = 'https://tile.openstreetmap.org/{z}/{x}/{y}.png';
const osmAttribution = '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';

@Component({
  imports: [DatePipe],
  templateUrl: './courier-location.component.html',
  styleUrl: './courier-location.component.css',
  encapsulation: ViewEncapsulation.None
})
export class CourierLocationComponent {
  readonly lang = inject(LanguageService);
  readonly tracking = inject(CourierTracking);
  readonly mapError = signal(false);
  readonly tileError = signal(false);
  private readonly canvas = viewChild.required<ElementRef<HTMLDivElement>>('canvas');
  private readonly document = inject(DOCUMENT);
  private leaflet?: typeof import('leaflet');
  private map?: LeafletMap;
  private marker?: CircleMarker;
  private observer?: ResizeObserver;
  private destroyed = false;

  constructor() {
    afterNextRender(() => void this.loadMap());
    effect(() => {
      this.tracking.point();
      this.drawLocation();
    });
    inject(DestroyRef).onDestroy(() => {
      this.destroyed = true;
      this.observer?.disconnect();
      this.map?.remove();
    });
  }

  async loadMap() {
    this.mapError.set(false);
    try {
      const leaflet = await import('leaflet/dist/leaflet-src.esm.js');
      if (this.destroyed || this.map) return;
      this.leaflet = leaflet;
      this.drawLocation();
    } catch {
      if (!this.destroyed) this.mapError.set(true);
    }
  }

  private drawLocation() {
    const point = this.tracking.point();
    if (!point || !this.leaflet) return;
    const latLng: [number, number] = [point.latitude, point.longitude];
    if (this.map && this.marker) {
      if (this.marker.getLatLng().equals(latLng)) return;
      this.marker.setLatLng(latLng);
      this.map.panInside(latLng, { padding: [32, 32] });
      return;
    }

    const leaflet = this.leaflet;
    const host = this.canvas().nativeElement;
    this.map = leaflet.map(host, { zoomControl: false, scrollWheelZoom: false }).setView(latLng, 15);
    leaflet.control.zoom({ position: 'topleft', zoomInTitle: this.lang.text('تكبير الخريطة'), zoomOutTitle: this.lang.text('تصغير الخريطة') }).addTo(this.map);
    this.map.attributionControl.setPrefix(false);
    const source = this.document.querySelector<HTMLMetaElement>('meta[name="wasalha-map-tiles"]')?.content || osmTiles;
    const attribution = this.document.createElement('span');
    attribution.textContent = this.document.querySelector<HTMLMetaElement>('meta[name="wasalha-map-attribution"]')?.content || '';
    leaflet.tileLayer(source, { maxZoom: 19, attribution: source === osmTiles ? osmAttribution : attribution.innerHTML })
      .on('tileload', () => this.tileError.set(false))
      .on('tileerror', () => this.tileError.set(true))
      .addTo(this.map);
    this.marker = leaflet.circleMarker(latLng, { radius: 8, color: '#fff', weight: 2, fillColor: '#22c550', fillOpacity: 1 })
      .addTo(this.map).bindTooltip(this.lang.text('موقعك الحالي'));
    this.observer = new ResizeObserver(() => this.map?.invalidateSize());
    this.observer.observe(host);
  }
}
