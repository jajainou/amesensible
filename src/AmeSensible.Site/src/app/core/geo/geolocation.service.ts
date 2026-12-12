import { inject, Injectable, signal } from '@angular/core';
import { APP_CONFIG } from '../config/app-config';

export interface Position {
  latitude: number;
  longitude: number;
}

export type GeolocationFailure = 'denied' | 'unavailable' | 'timeout';

/** The user's position (browser geolocation), with a default fallback. */
@Injectable({ providedIn: 'root' })
export class GeolocationService {
  private readonly config = inject(APP_CONFIG);

  /** Last known position; the default position until the browser answers. */
  readonly position = signal<Position>(this.config.defaultPosition);
  readonly located = signal(false);
  readonly locating = signal(false);

  /** Why the last request failed; null when it succeeded. */
  readonly failure = signal<GeolocationFailure | null>(null);

  /**
   * Asks the browser for the current position. Resolves with the last known (or default)
   * position when it fails: check `failure` before treating it as the user's position.
   */
  async locate(): Promise<Position> {
    this.locating.set(true);
    try {
      const { coords } = await this.request();
      this.position.set({ latitude: coords.latitude, longitude: coords.longitude });
      this.located.set(true);
      this.failure.set(null);
    } catch (error) {
      console.warn('Geolocation failed', error);
      this.failure.set(toFailure(error));
    } finally {
      this.locating.set(false);
    }
    return this.position();
  }

  /** GPS first; indoors it often fails, so retry with the coarser network position. */
  private async request(): Promise<GeolocationPosition> {
    if (!('geolocation' in navigator)) {
      throw new Error('Geolocation is not supported');
    }
    try {
      return await currentPosition({
        enableHighAccuracy: true,
        timeout: 10_000,
        maximumAge: 60_000,
      });
    } catch (error) {
      if (toFailure(error) === 'denied') {
        throw error;
      }
      return currentPosition({ enableHighAccuracy: false, timeout: 10_000, maximumAge: 300_000 });
    }
  }
}

function currentPosition(options: PositionOptions): Promise<GeolocationPosition> {
  return new Promise((resolve, reject) =>
    navigator.geolocation.getCurrentPosition(resolve, reject, options),
  );
}

/** Codes of GeolocationPositionError: 1 denied, 2 unavailable, 3 timeout. */
function toFailure(error: unknown): GeolocationFailure {
  const code = (error as Partial<GeolocationPositionError> | null)?.code;
  return code === 1 ? 'denied' : code === 3 ? 'timeout' : 'unavailable';
}
