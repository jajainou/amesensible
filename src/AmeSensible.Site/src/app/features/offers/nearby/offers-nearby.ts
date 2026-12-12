import { NgTemplateOutlet } from '@angular/common';
import {
  Component,
  computed,
  inject,
  OnInit,
  signal,
  ChangeDetectionStrategy,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { DONATION_CATEGORIES, HelpCategory } from '../../../core/api/models';
import { apiResource } from '../../../core/api/api-resource';
import { OffersApi } from '../../../core/api/offers.api';
import { SoulsInNeedApi } from '../../../core/api/souls-in-need.api';
import { AuthService } from '../../../core/auth/auth.service';
import { GeolocationService } from '../../../core/geo/geolocation.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { Icon } from '../../../shared/icon/icon';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DistancePipe } from '../../../shared/pipes/distance.pipe';
import { PluralPipe } from '../../../shared/pipes/plural.pipe';
import { SearchFilters } from '../../../shared/search-filters/search-filters';
import { LoadError } from '../../../shared/load-error/load-error';

interface ExpectedCategory {
  category: HelpCategory;
  count: number;
  urgent: boolean;
  /** Distance of the closest person, in meters. */
  distance: number;
}

/** What I can give and who waits for it, then the donations available around me (collected by intermediaries). */
@Component({
  selector: 'ams-offers-nearby',
  imports: [
    NgTemplateOutlet,
    RouterLink,
    TranslatePipe,
    MapView,
    SearchFilters,
    DistancePipe,
    PluralPipe,
    Icon,
    LoadError,
  ],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './offers-nearby.html',
  styleUrl: './offers-nearby.scss',
})
export class OffersNearby implements OnInit {
  private readonly api = inject(OffersApi);
  private readonly soulsApi = inject(SoulsInNeedApi);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly geolocation = inject(GeolocationService);
  protected readonly lang = inject(LanguageService).current;

  protected readonly category = signal<HelpCategory | null>(null);
  protected readonly radius = signal(5000);
  /** Small screens: the list comes first, the map on demand. */
  protected readonly mapOpen = signal(false);
  protected readonly categories = DONATION_CATEGORIES;

  protected readonly offers = apiResource({
    params: () => ({
      ...this.geolocation.position(),
      distanceInMeters: this.radius(),
      category: this.category(),
    }),
    stream: ({ params }) => this.api.nearby(params),
  });

  protected readonly souls = apiResource({
    params: () => ({
      ...this.geolocation.position(),
      distanceInMeters: this.radius(),
      category: null,
    }),
    stream: ({ params }) => this.soulsApi.nearby(params),
  });

  /** The needs nobody takes care of yet, by category: urgent ones first, then the most requested. */
  protected readonly expected = computed<ExpectedCategory[]>(() => {
    const byCategory = new Map<HelpCategory, ExpectedCategory>();
    for (const soul of this.souls.value() ?? []) {
      const distance = soul.distanceInMeters ?? Infinity;
      for (const { category, isUrgent } of soul.needs.filter((n) => n.status === 'Open')) {
        const known = byCategory.get(category);
        byCategory.set(category, {
          category,
          count: (known?.count ?? 0) + 1,
          urgent: isUrgent || !!known?.urgent,
          distance: Math.min(distance, known?.distance ?? Infinity),
        });
      }
    }
    return [...byCategory.values()]
      .sort((a, b) => Number(b.urgent) - Number(a.urgent) || b.count - a.count)
      .slice(0, 4);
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
