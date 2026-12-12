import { TestBed } from '@angular/core/testing';
import { provideTranslateService } from '@ngx-translate/core';
import * as L from 'leaflet';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { MapView } from './map-view';

describe('MapView', () => {
  afterEach(() => vi.unstubAllGlobals());

  it('shows the labels written by users as text, never as HTML', () => {
    vi.stubGlobal(
      'ResizeObserver',
      class {
        observe = vi.fn();
        disconnect = vi.fn();
      },
    );
    TestBed.configureTestingModule({ imports: [MapView], providers: [provideTranslateService()] });
    const label = '<img src=x onerror=alert(1)>';
    const fixture = TestBed.createComponent(MapView);
    fixture.componentRef.setInput('center', { latitude: 50.8, longitude: 4.3 });
    fixture.componentRef.setInput('markers', [
      { id: 1, kind: 'point', latitude: 50.8, longitude: 4.3, label },
    ]);
    fixture.detectChanges();

    const { layer } = fixture.componentInstance as unknown as { layer: L.LayerGroup };
    (layer.getLayers()[0] as L.CircleMarker).openTooltip();

    const tooltip = (fixture.nativeElement as HTMLElement).querySelector('.leaflet-tooltip');
    expect(tooltip?.textContent).toBe(label);
    expect(tooltip?.querySelector('img')).toBeNull();
  });
});
