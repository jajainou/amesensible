import { Pipe, PipeTransform } from '@angular/core';
import { Position } from '../../core/geo/geolocation.service';

/**
 * Directions on openstreetmap.org. For public places only: the position of a Soul In Need
 * must never be sent to another site.
 */
@Pipe({ name: 'directionsUrl' })
export class DirectionsUrlPipe implements PipeTransform {
  transform({ latitude, longitude }: Position): string {
    return `https://www.openstreetmap.org/directions?to=${latitude}%2C${longitude}`;
  }
}
