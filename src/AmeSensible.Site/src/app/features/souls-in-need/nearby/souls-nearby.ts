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
import { SoulsInNeedApi } from '../../../core/api/souls-in-need.api';
import { GeolocationService } from '../../../core/geo/geolocation.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DistancePipe } from '../../../shared/pipes/distance.pipe';
import { SearchFilters } from '../../../shared/search-filters/search-filters';

/** Scenario AS → AB: the Souls In Need around me. */
@Component({
  selector: 'ams-souls-nearby',
  imports: [RouterLink, TranslatePipe, MapView, SearchFilters, DistancePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './souls-nearby.html',
})
export class SoulsNearby implements OnInit {
  private readonly api = inject(SoulsInNeedApi);
  private readonly router = inject(Router);
  protected readonly geolocation = inject(GeolocationService);
  protected readonly lang = inject(LanguageService).current;

  protected readonly category = signal<HelpCategory | null>(null);
  protected readonly radius = signal(5000);

  protected readonly souls = rxResource({
    params: () => ({
      ...this.geolocation.position(),
      distanceInMeters: this.radius(),
      category: this.category(),
    }),
    stream: ({ params }) => this.api.nearby(params),
  });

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

  protected openNeeds(needs: { status: string }[]): number {
    return needs.filter((n) => n.status === 'Open' || n.status === 'TakenCharge').length;
  }
}
