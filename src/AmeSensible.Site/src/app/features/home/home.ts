import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { StatsApi } from '../../core/api/stats.api';

@Component({
  selector: 'ams-home',
  imports: [RouterLink, TranslatePipe],
  templateUrl: './home.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './home.scss',
})
export class Home {
  private readonly statsApi = inject(StatsApi);

  protected readonly stats = rxResource({ stream: () => this.statsApi.get() });
}
