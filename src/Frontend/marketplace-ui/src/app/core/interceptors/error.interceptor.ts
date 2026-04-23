import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { Router } from '@angular/router';
import { NotificationService } from '../../shared/services/notification.service';
import { AuthService } from '../services/auth.service';

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const notification = inject(NotificationService);
  const router = inject(Router);
  const authService = inject(AuthService);

  return next(req).pipe(
    catchError((error: HttpErrorResponse) => {
      // Skip error handling for certain endpoints
      const skipEndpoints = ['/auth/refresh'];
      if (skipEndpoints.some(endpoint => req.url.includes(endpoint))) {
        return throwError(() => error);
      }

      // Handle specific status codes globally
      switch (error.status) {
        case 0:
          // Network error - show once, don't spam
          notification.httpError(error, 'Connection');
          break;

        case 401:
          // Unauthorized - redirect to login if not already there
          if (!req.url.includes('/auth/login') && !req.url.includes('/auth/register')) {
            authService.logout();
            router.navigate(['/auth/login'], {
              queryParams: { returnUrl: router.url, reason: 'session_expired' }
            });
            notification.warning('Session Expired', {
              message: 'Your session has expired. Please log in again.',
              duration: 6000
            });
          }
          break;

        case 403:
          // Forbidden - notify user
          notification.httpError(error, 'Permission');
          break;

        case 404:
          // Not found - silently pass through, let component handle
          break;

        case 500:
        case 502:
        case 503:
        case 504:
          // Server errors - show notification
          notification.httpError(error, 'Server');
          break;
      }

      // Re-throw the error so components can still handle it if needed
      return throwError(() => error);
    })
  );
};
