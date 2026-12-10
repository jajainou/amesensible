import { DatePipe } from '@angular/common';
import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { rxResource } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { TranslatePipe } from '@ngx-translate/core';
import { of } from 'rxjs';
import { DistributionPointsApi } from '../../core/api/distribution-points.api';
import { OffersApi } from '../../core/api/offers.api';
import { SoulsInNeedApi } from '../../core/api/souls-in-need.api';
import { AuthService } from '../../core/auth/auth.service';
import { LanguageService } from '../../core/i18n/language.service';

/** What I reported, what I give, what I take charge of. */
@Component({
  selector: 'ams-my-activity',
  imports: [RouterLink, TranslatePipe, DatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './my-activity.html',
})
export class MyActivity {
  protected readonly auth = inject(AuthService);
  protected readonly lang = inject(LanguageService).current;
  private readonly soulsApi = inject(SoulsInNeedApi);
  private readonly offersApi = inject(OffersApi);
  private readonly pointsApi = inject(DistributionPointsApi);

  protected readonly souls = rxResource({ stream: () => this.soulsApi.mine() });
  protected readonly offers = rxResource({ stream: () => this.offersApi.mine() });
  protected readonly points = rxResource({
    params: () => this.auth.isIntermediary(),
    stream: ({ params }) => (params ? this.pointsApi.mine() : of([])),
  });
}
