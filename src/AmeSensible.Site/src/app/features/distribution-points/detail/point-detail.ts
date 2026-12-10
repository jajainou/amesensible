import { Component, computed, inject, input, signal, ChangeDetectionStrategy } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { firstValueFrom } from 'rxjs';
import { DistributionPointsApi } from '../../../core/api/distribution-points.api';
import { AuthService } from '../../../core/auth/auth.service';
import { NotificationService } from '../../../core/notifications/notification.service';
import { MapMarker, MapView } from '../../../shared/map/map-view';

@Component({
  selector: 'ams-point-detail',
  imports: [RouterLink, TranslatePipe, MapView],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './point-detail.html',
})
export class PointDetail {
  private readonly api = inject(DistributionPointsApi);
  private readonly notifications = inject(NotificationService);
  protected readonly auth = inject(AuthService);

  readonly id = input.required<string>();

  protected readonly busy = signal(false);

  protected readonly point = rxResource({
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

  protected directionsUrl(latitude: number, longitude: number): string {
    return `https://www.openstreetmap.org/directions?to=${latitude}%2C${longitude}`;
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
