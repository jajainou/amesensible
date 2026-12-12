import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { Icon, IconName } from '../../shared/icon/icon';
import { Emergency } from '../../shared/emergency/emergency';
import { apiResource } from '../../core/api/api-resource';
import { StatsApi } from '../../core/api/stats.api';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  selector: 'ams-home',
  imports: [RouterLink, TranslatePipe, Icon, Emergency],
  templateUrl: './home.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './home.scss',
})
export class Home {
  private readonly statsApi = inject(StatsApi);
  protected readonly auth = inject(AuthService);

  /** Those who need help come first: they have the least time to search. */
  protected readonly doors: { key: string; link: string; icon: IconName }[] = [
    { key: 'need', link: '/distribution-points', icon: 'pin' },
    { key: 'see', link: '/souls-in-need/report', icon: 'heart' },
    { key: 'give', link: '/offers', icon: 'gift' },
  ];

  protected readonly stats = apiResource({ stream: () => this.statsApi.get() });
}
