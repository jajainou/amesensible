import {
  AfterViewInit,
  Component,
  effect,
  ElementRef,
  input,
  OnDestroy,
  output,
  signal,
  viewChild,
  ChangeDetectionStrategy,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import * as L from 'leaflet';
import { Position } from '../../core/geo/geolocation.service';

export type MarkerKind = 'soul' | 'offer' | 'point' | 'me' | 'pick';

export interface MapMarker {
  id: string | number;
  latitude: number;
  longitude: number;
  kind: MarkerKind;
  label: string;
}

const MARKER_COLORS: Record<MarkerKind, string> = {
  soul: '#d93a4a',
  offer: '#f2b705',
  point: '#2f7d5b',
  me: '#1d2240',
  pick: '#d93a4a',
};

/**
 * OpenStreetMap map (Leaflet). The map is a complement: every page also lists its content as text.
 */
@Component({
  selector: 'ams-map',
  imports: [TranslatePipe],
  templateUrl: './map-view.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './map-view.scss',
})
export class MapView implements AfterViewInit, OnDestroy {
  readonly center = input.required<Position>();
  readonly markers = input<MapMarker[]>([]);
  /** Search radius drawn around the center, in meters. */
  readonly radius = input<number | null>(null);
  readonly zoom = input(14);
  readonly label = input('');
  /**
   * Touch screens: lets one finger move the map, to pick a position. By default one finger scrolls the page
   * and two fingers move the map, so that the map never traps the reader.
   */
  readonly draggable = input(false);

  readonly picked = output<Position>();
  readonly markerSelected = output<MapMarker>();

  private readonly container = viewChild.required<ElementRef<HTMLDivElement>>('map');
  private map?: L.Map;
  private readonly layer = L.layerGroup();
  private readonly touchScreen = window.matchMedia?.('(pointer: coarse)').matches ?? false;

  protected readonly gestureHint = signal(false);
  private resizeObserver?: ResizeObserver;
  private gestureHintTimer?: ReturnType<typeof setTimeout>;

  constructor() {
    effect(() => this.render(this.center(), this.markers(), this.radius()));
  }

  ngAfterViewInit(): void {
    const center = this.center();
    this.map = L.map(this.container().nativeElement, {
      zoomControl: true,
      attributionControl: true,
      dragging: this.draggable() || !this.touchScreen,
    }).setView([center.latitude, center.longitude], this.zoom());
    L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
      maxZoom: 19,
      attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a>',
    }).addTo(this.map);
    this.layer.addTo(this.map);
    this.map.on('click', (event: L.LeafletMouseEvent) =>
      this.picked.emit({ latitude: event.latlng.lat, longitude: event.latlng.lng }),
    );
    this.render(center, this.markers(), this.radius());
    // The map may be hidden at first: Leaflet must know when it gets its size.
    this.resizeObserver = new ResizeObserver(() => this.map?.invalidateSize());
    this.resizeObserver.observe(this.container().nativeElement);
  }

  protected onTouchMove(event: TouchEvent): void {
    if (this.draggable() || !this.touchScreen) {
      return;
    }
    clearTimeout(this.gestureHintTimer);
    this.gestureHint.set(event.touches.length === 1);
    this.gestureHintTimer = setTimeout(() => this.gestureHint.set(false), 1000);
  }

  ngOnDestroy(): void {
    clearTimeout(this.gestureHintTimer);
    this.resizeObserver?.disconnect();
    this.map?.remove();
  }

  private render(center: Position, markers: MapMarker[], radius: number | null): void {
    if (!this.map) {
      return;
    }
    this.layer.clearLayers();
    if (radius) {
      L.circle([center.latitude, center.longitude], {
        radius,
        color: '#1d2240',
        weight: 1,
        fillOpacity: 0.04,
        interactive: false,
      }).addTo(this.layer);
    }
    for (const marker of markers) {
      const circle = L.circleMarker([marker.latitude, marker.longitude], {
        radius: marker.kind === 'me' ? 7 : 10,
        color: '#ffffff',
        weight: 2,
        fillColor: MARKER_COLORS[marker.kind],
        fillOpacity: 1,
      }).addTo(this.layer);
      if (marker.label) {
        circle.bindTooltip(textElement(marker.label));
      }
      circle.on('click', () => this.markerSelected.emit(marker));
    }
    this.map.panTo([center.latitude, center.longitude]);
  }
}

/** Leaflet renders strings as HTML: the labels are written by users, so they are only ever given as text. */
function textElement(text: string): HTMLElement {
  const element = document.createElement('span');
  element.textContent = text;
  return element;
}
