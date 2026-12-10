import { Component, computed, inject, input, model, ChangeDetectionStrategy } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { GeolocationService, Position } from '../../core/geo/geolocation.service';
import { MapMarker, MapView } from '../map/map-view';

/** Chooses a position: the user's current position, or a point clicked on the map. */
@Component({
  selector: 'ams-position-picker',
  imports: [MapView, TranslatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './position-picker.html',
})
export class PositionPicker {
  protected readonly geolocation = inject(GeolocationService);

  readonly position = model<Position | null>(null);
  readonly hint = input('position.pick-hint');

  protected readonly center = computed(() => this.position() ?? this.geolocation.position());
  protected readonly markers = computed<MapMarker[]>(() => {
    const position = this.position();
    return position ? [{ id: 'picked', kind: 'pick', label: '', ...position }] : [];
  });

  protected async useMyPosition(): Promise<void> {
    this.position.set(await this.geolocation.locate());
  }
}
