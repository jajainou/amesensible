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
import { DistributionPointsApi } from '../../../core/api/distribution-points.api';
import { HelpCategory } from '../../../core/api/models';
import { AuthService } from '../../../core/auth/auth.service';
import { GeolocationService } from '../../../core/geo/geolocation.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DistancePipe } from '../../../shared/pipes/distance.pipe';
import { SearchFilters } from '../../../shared/search-filters/search-filters';

/** Scenario AB → PDD: public, no account needed. */
@Component({
  selector: 'ams-points-nearby',
  imports: [RouterLink, TranslatePipe, MapView, SearchFilters, DistancePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './points-nearby.html',
})
export class PointsNearby implements OnInit {
  private readonly api = inject(DistributionPointsApi);
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly geolocation = inject(GeolocationService);
  protected readonly lang = inject(LanguageService).current;

  protected readonly category = signal<HelpCategory | null>(null);
  protected readonly radius = signal(5000);

  protected readonly points = rxResource({
    params: () => ({
      ...this.geolocation.position(),
      distanceInMeters: this.radius(),
      category: this.category(),
    }),
    stream: ({ params }) => this.api.nearby(params),
  });

  protected readonly markers = computed<MapMarker[]>(() => [
    { id: 'me', kind: 'me', label: '', ...this.geolocation.position() },
    ...(this.points.value() ?? []).map((p) => ({
      id: p.id,
      kind: 'point' as const,
      latitude: p.latitude,
      longitude: p.longitude,
      label: p.name,
    })),
  ]);

  ngOnInit(): void {
    void this.geolocation.locate();
  }

  protected open(marker: MapMarker): void {
    if (marker.kind === 'point') {
      void this.router.navigate(['/distribution-points', marker.id]);
    }
  }
}
