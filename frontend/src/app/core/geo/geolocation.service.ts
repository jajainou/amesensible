import { inject, Injectable, signal } from '@angular/core';
import { APP_CONFIG } from '../config/app-config';

export interface Position {
  latitude: number;
  longitude: number;
}

/** The user's position (browser geolocation), with a default fallback. */
@Injectable({ providedIn: 'root' })
export class GeolocationService {
  private readonly config = inject(APP_CONFIG);

  /** Last known position; the default position until the browser answers. */
  readonly position = signal<Position>(this.config.defaultPosition);
  readonly located = signal(false);
  readonly locating = signal(false);

  /** Asks the browser for the current position. Resolves with the fallback when refused. */
  locate(): Promise<Position> {
    if (!('geolocation' in navigator)) {
      return Promise.resolve(this.position());
    }
    this.locating.set(true);
    return new Promise((resolve) => {
      navigator.geolocation.getCurrentPosition(
        ({ coords }) => {
          const position = { latitude: coords.latitude, longitude: coords.longitude };
          this.position.set(position);
          this.located.set(true);
          this.locating.set(false);
          resolve(position);
        },
        () => {
          this.locating.set(false);
          resolve(this.position());
        },
        { enableHighAccuracy: true, timeout: 10_000, maximumAge: 60_000 },
      );
    });
  }
}
