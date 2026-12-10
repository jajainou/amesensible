import { Component, inject } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { NotificationService } from '../../core/notifications/notification.service';

@Component({
  selector: 'ams-toasts',
  imports: [TranslatePipe],
  templateUrl: './toasts.html',
  styleUrl: './toasts.scss',
})
export class Toasts {
  protected readonly notifications = inject(NotificationService);
}
