import {
  Component,
  computed,
  inject,
  OnInit,
  signal,
  ChangeDetectionStrategy,
} from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { HelpCategory } from '../../../core/api/models';
import { OffersApi } from '../../../core/api/offers.api';
import { AuthService } from '../../../core/auth/auth.service';
import { GeolocationService } from '../../../core/geo/geolocation.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DistancePipe } from '../../../shared/pipes/distance.pipe';
import { SearchFilters } from '../../../shared/search-filters/search-filters';

/** The donations available around me (collected by intermediaries). */
@Component({
  selector: 'ams-offers-nearby',
  imports: [RouterLink, TranslatePipe, MapView, SearchFilters, DistancePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './offers-nearby.html',
})
export class OffersNearby implements OnInit {
  private readonly api = inject(OffersApi);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly geolocation = inject(GeolocationService);
  protected readonly lang = inject(LanguageService).current;

  protected readonly category = signal<HelpCategory | null>(null);
  protected readonly radius = signal(5000);

  protected readonly offers = rxResource({
    params: () => ({
      ...this.geolocation.position(),
      distanceInMeters: this.radius(),
      category: this.category(),
    }),
    stream: ({ params }) => this.api.nearby(params),
  });

  protected readonly markers = computed<MapMarker[]>(() => [
    { id: 'me', kind: 'me', label: '', ...this.geolocation.position() },
    ...(this.offers.value() ?? [])
      .filter((o) => o.latitude !== null && o.longitude !== null)
      .map((o) => ({
        id: o.id,
        kind: 'offer' as const,
        latitude: o.latitude!,
        longitude: o.longitude!,
        label: o.title,
      })),
  ]);

  ngOnInit(): void {
    void this.geolocation.locate();
  }

  protected open(marker: MapMarker): void {
    if (marker.kind === 'offer') {
      void this.router.navigate(['/offers', marker.id]);
    }
  }
}
