import { ErrorHandler, Injectable, inject } from '@angular/core';
import { NotificationService } from '../services/notification.service';

@Injectable()
export class GlobalErrorHandler implements ErrorHandler {
  private readonly notifications = inject(NotificationService);

  handleError(error: unknown): void {
    console.error('Unhandled error:', error);

    if (error instanceof Error && error.message) {
      if (!error.message.includes('ExpressionChangedAfterItHasBeenCheckedError')) {
        this.notifications.error('Ocurrió un error inesperado.');
      }
    }
  }
}
