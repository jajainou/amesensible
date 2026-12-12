import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';

/** What an intermediary commits itself to. */
@Component({
  selector: 'ams-charter',
  imports: [TranslatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './charter.html',
})
export class Charter {
  protected readonly commitments = ['free', 'grocery', 'news', 'dignity', 'sanction'];
}
