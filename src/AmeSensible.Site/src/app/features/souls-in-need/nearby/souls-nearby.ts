import {
  Component,
  computed,
  inject,
  input,
  linkedSignal,
  OnInit,
  signal,
  ChangeDetectionStrategy,
} from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { HELP_CATEGORIES, HelpCategory } from '../../../core/api/models';
import { apiResource } from '../../../core/api/api-resource';
import { SoulsInNeedApi } from '../../../core/api/souls-in-need.api';
import { GeolocationService } from '../../../core/geo/geolocation.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { Icon } from '../../../shared/icon/icon';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DistancePipe } from '../../../shared/pipes/distance.pipe';
import { PluralPipe } from '../../../shared/pipes/plural.pipe';
import { RelativeTimePipe } from '../../../shared/pipes/relative-time.pipe';
import { SearchFilters } from '../../../shared/search-filters/search-filters';
import { LoadError } from '../../../shared/load-error/load-error';

/** Scenario AS → AB: the Souls In Need around me. */
@Component({
  selector: 'ams-souls-nearby',
  imports: [
    RouterLink,
    TranslatePipe,
    MapView,
    SearchFilters,
    DistancePipe,
    PluralPipe,
    RelativeTimePipe,
    Icon,
    LoadError,
  ],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './souls-nearby.html',
})
export class SoulsNearby implements OnInit {
  private readonly api = inject(SoulsInNeedApi);
  private readonly router = inject(Router);
  protected readonly geolocation = inject(GeolocationService);
  protected readonly lang = inject(LanguageService).current;

  /** Query parameter: category searched first (e.g. Food). */
  readonly requested = input<string>(undefined, { alias: 'category' });
  protected readonly category = linkedSignal<HelpCategory | null>(
    () => HELP_CATEGORIES.find((c) => c === this.requested()) ?? null,
  );
  protected readonly radius = signal(5000);
  /** Small screens: the list comes first, the map on demand. */
  protected readonly mapOpen = signal(false);

  protected readonly souls = apiResource({
    params: () => ({
      ...this.geolocation.position(),
      distanceInMeters: this.radius(),
      category: this.category(),
    }),
    stream: ({ params }) => this.api.nearby(params),
  });

  protected readonly count = computed(() => this.souls.value()?.length ?? 0);

  protected readonly markers = computed<MapMarker[]>(() => [
    { id: 'me', kind: 'me', label: '', ...this.geolocation.position() },
    ...(this.souls.value() ?? []).map((s) => ({
      id: s.id,
      kind: 'soul' as const,
      latitude: s.latitude,
      longitude: s.longitude,
      label: s.description ?? '',
    })),
  ]);

  ngOnInit(): void {
    void this.geolocation.locate();
  }

  protected open(marker: MapMarker): void {
    if (marker.kind === 'soul') {
      void this.router.navigate(['/souls-in-need', marker.id]);
    }
  }
}
