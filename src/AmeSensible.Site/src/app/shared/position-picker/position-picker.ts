import {
  Component,
  computed,
  inject,
  input,
  model,
  signal,
  ChangeDetectionStrategy,
} from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import {
  GeolocationFailure,
  GeolocationService,
  Position,
} from '../../core/geo/geolocation.service';
import { Icon } from '../icon/icon';
import { MapMarker, MapView } from '../map/map-view';

/** Chooses a position: the user's current position, or a point clicked on the map. */
@Component({
  selector: 'ams-position-picker',
  imports: [MapView, TranslatePipe, Icon],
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

  /** Shown only after the user asked for their position. */
  protected readonly failure = signal<GeolocationFailure | null>(null);

  protected async useMyPosition(): Promise<void> {
    this.failure.set(null);
    const position = await this.geolocation.locate();
    const failure = this.geolocation.failure();
    this.failure.set(failure);
    // Never pick the fallback position: the person would be reported at the wrong place.
    if (!failure) {
      this.position.set(position);
    }
  }

  protected pick(position: Position): void {
    this.failure.set(null);
    this.position.set(position);
  }
}
