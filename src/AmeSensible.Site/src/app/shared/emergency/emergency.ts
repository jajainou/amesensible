import { ChangeDetectionStrategy, Component } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { Icon } from '../icon/icon';

/** The network does not replace the emergency services: 112 in the whole European Union. */
@Component({
  selector: 'ams-emergency',
  imports: [TranslatePipe, Icon],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './emergency.html',
})
export class Emergency {}
