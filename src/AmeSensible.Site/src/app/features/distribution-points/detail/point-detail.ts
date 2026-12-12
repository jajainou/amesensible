import {
  Component,
  computed,
  effect,
  inject,
  input,
  signal,
  ChangeDetectionStrategy,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe, TranslateService } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { apiResource } from '../../../core/api/api-resource';
import { DistributionPointsApi } from '../../../core/api/distribution-points.api';
import { AuthService } from '../../../core/auth/auth.service';
import { LanguageService } from '../../../core/i18n/language.service';
import { NotificationService } from '../../../core/notifications/notification.service';
import { SeoService } from '../../../core/seo/seo.service';
import { Icon } from '../../../shared/icon/icon';
import { MapMarker, MapView } from '../../../shared/map/map-view';
import { DirectionsUrlPipe } from '../../../shared/pipes/directions-url.pipe';
import { LoadError } from '../../../shared/load-error/load-error';
import { ReportAbuse } from '../../../shared/report-abuse/report-abuse';

@Component({
  selector: 'ams-point-detail',
  imports: [RouterLink, TranslatePipe, MapView, DirectionsUrlPipe, Icon, LoadError, ReportAbuse],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './point-detail.html',
})
export class PointDetail {
  private readonly api = inject(DistributionPointsApi);
  private readonly notifications = inject(NotificationService);
  protected readonly auth = inject(AuthService);

  readonly id = input.required<string>();

  protected readonly busy = signal(false);

  protected readonly point = apiResource({
    params: () => Number(this.id()),
    stream: ({ params }) => this.api.get(params),
  });

  protected readonly markers = computed<MapMarker[]>(() => {
    const p = this.point.value();
    return p
      ? [{ id: p.id, kind: 'point', latitude: p.latitude, longitude: p.longitude, label: p.name }]
      : [];
  });

  protected readonly canManage = computed(
    () => !!this.point.value()?.managedByMe || this.auth.isAdmin(),
  );

  constructor() {
    const seo = inject(SeoService);
    const translate = inject(TranslateService);
    const language = inject(LanguageService).current;
    effect(() => {
      language(); // the texts change with the language
      const p = this.point.value();
      if (!p) {
        return;
      }
      const type = translate.instant(`points.type.${p.type}`);
      const help = p.categories.map((c) => translate.instant(`category.${c}`)).join(', ');
      seo.describe({
        title: `${p.name}, ${type}`,
        description: [`${type}, ${p.address}`, help, p.openingHours]
          .filter(Boolean)
          .join(' · ')
          .replace(/\s+/g, ' '),
      });
    });
  }

  protected async setActive(active: boolean): Promise<void> {
    this.busy.set(true);
    try {
      this.point.set(await firstValueFrom(this.api.setActive(Number(this.id()), active)));
      this.notifications.success(active ? 'points.activate-done' : 'points.deactivate-done');
    } finally {
      this.busy.set(false);
    }
  }
}
