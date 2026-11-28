import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { NotificationService } from '../services/notification.service';
import { ProblemDetails } from '../../shared/models';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const notifications = inject(NotificationService);

  return next(req).pipe(
    catchError((error) => {
      if (error.status === 401) {
        auth.logout();
        notifications.error('Sesión expirada. Inicie sesión nuevamente.');
      } else if (error.status === 403) {
        notifications.warning('No tiene permisos para realizar esta acción.');
      } else if (error.status === 0) {
        notifications.error('No se pudo conectar al servidor. Verifique su conexión.');
      } else if (error.status >= 400 && error.status < 500) {
        const problem = error.error as ProblemDetails | null;
        const message = problem?.detail ?? problem?.title ?? 'Ocurrió un error.';
        notifications.error(message);
      } else if (error.status >= 500) {
        notifications.error('Error inesperado del servidor. Intente de nuevo más tarde.');
      }

      return throwError(() => error);
    }),
  );
};
