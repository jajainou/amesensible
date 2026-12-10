import { Injectable, signal } from '@angular/core';

export interface Notification {
  id: number;
  kind: 'success' | 'error';
  /** Translation key. */
  message: string;
  params?: Record<string, unknown>;
}

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private nextId = 1;
  readonly notifications = signal<Notification[]>([]);

  success(message: string, params?: Record<string, unknown>): void {
    this.push({ kind: 'success', message, params });
  }

  error(message: string, params?: Record<string, unknown>): void {
    this.push({ kind: 'error', message, params });
  }

  dismiss(id: number): void {
    this.notifications.update((list) => list.filter((n) => n.id !== id));
  }

  private push(notification: Omit<Notification, 'id'>): void {
    const id = this.nextId++;
    this.notifications.update((list) => [...list, { ...notification, id }]);
    setTimeout(() => this.dismiss(id), notification.kind === 'error' ? 8000 : 4000);
  }
}
