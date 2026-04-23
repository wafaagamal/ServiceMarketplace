import { Injectable } from '@angular/core';
import { BehaviorSubject } from 'rxjs';
import { HttpErrorResponse } from '@angular/common/http';

export interface NotificationAction {
  label: string;
  callback: () => void;
  primary?: boolean;
}

export interface Notification {
  id: string;
  type: 'success' | 'error' | 'warning' | 'info';
  title: string;
  message?: string;
  details?: string[];
  duration?: number;
  action?: NotificationAction;
  dismissible?: boolean;
  expanded?: boolean;
}

export interface NotificationOptions {
  message?: string;
  details?: string[];
  duration?: number;
  action?: NotificationAction;
  dismissible?: boolean;
}

@Injectable({
  providedIn: 'root'
})
export class NotificationService {
  private notifications$ = new BehaviorSubject<Notification[]>([]);
  notifications = this.notifications$.asObservable();

  // Prevent duplicate notifications within this time window
  private recentMessages = new Map<string, number>();
  private readonly DEDUPE_WINDOW = 3000; // 3 seconds

  success(title: string, options?: NotificationOptions | string): void {
    const opts = typeof options === 'string' ? { message: options } : options;
    this.show({ type: 'success', title, duration: 5000, ...opts });
  }

  error(title: string, options?: NotificationOptions | string): void {
    const opts = typeof options === 'string' ? { message: options } : options;
    this.show({ type: 'error', title, duration: 8000, dismissible: true, ...opts });
  }

  warning(title: string, options?: NotificationOptions | string): void {
    const opts = typeof options === 'string' ? { message: options } : options;
    this.show({ type: 'warning', title, duration: 6000, ...opts });
  }

  info(title: string, options?: NotificationOptions | string): void {
    const opts = typeof options === 'string' ? { message: options } : options;
    this.show({ type: 'info', title, duration: 5000, ...opts });
  }

  /**
   * Show error notification from HTTP error with smart message extraction
   */
  httpError(error: HttpErrorResponse, context?: string): void {
    const { title, message, details } = this.parseHttpError(error, context);
    this.error(title, { message, details, duration: 10000, dismissible: true });
  }

  /**
   * Parse HTTP error into user-friendly components
   */
  private parseHttpError(error: HttpErrorResponse, context?: string): { title: string; message: string; details?: string[] } {
    const statusCode = error.status;
    const errorBody = error.error;

    // Network/Connection errors
    if (statusCode === 0) {
      return {
        title: 'Connection Failed',
        message: 'Unable to connect to the server. Please check your internet connection.',
        details: ['The server may be down or there might be a network issue', 'Try refreshing the page']
      };
    }

    // Gateway errors
    if (statusCode === 502 || statusCode === 503 || statusCode === 504) {
      const titles: Record<number, string> = {
        502: 'Bad Gateway',
        503: 'Service Unavailable', 
        504: 'Gateway Timeout'
      };
      return {
        title: titles[statusCode] || 'Server Error',
        message: 'The service is temporarily unavailable. Please try again later.',
        details: ['This is usually a temporary issue', 'Wait a few moments and try again']
      };
    }

    // Extract validation errors
    const validationErrors = this.extractValidationErrors(errorBody);

    // Specific status code handling
    switch (statusCode) {
      case 400:
        return {
          title: 'Invalid Request',
          message: errorBody?.message || 'The request contains invalid data.',
          details: validationErrors.length > 0 ? validationErrors : undefined
        };

      case 401:
        return {
          title: 'Authentication Required',
          message: errorBody?.message || 'Please sign in to continue.',
          details: ['Your session may have expired', 'Check your credentials']
        };

      case 403:
        return {
          title: 'Access Denied',
          message: errorBody?.message || 'You do not have permission to perform this action.'
        };

      case 404:
        return {
          title: `${context || 'Resource'} Not Found`,
          message: errorBody?.message || `The requested ${(context || 'item').toLowerCase()} could not be found.`
        };

      case 409:
        return {
          title: 'Conflict',
          message: errorBody?.message || 'This action conflicts with existing data.',
          details: ['A similar item may already exist', 'Try using different values']
        };

      case 422:
        return {
          title: 'Validation Failed',
          message: errorBody?.message || 'The submitted data is invalid.',
          details: validationErrors.length > 0 ? validationErrors : undefined
        };

      case 500:
        return {
          title: 'Server Error',
          message: 'Something went wrong on our end.',
          details: errorBody?.traceId ? [`Reference: ${errorBody.traceId}`] : ['Please try again later']
        };

      default:
        return {
          title: 'Error',
          message: errorBody?.message || `An error occurred (HTTP ${statusCode}).`
        };
    }
  }

  private extractValidationErrors(errorBody: any): string[] {
    const errors: string[] = [];
    if (!errorBody) return errors;

    // Handle array of errors
    if (errorBody.errors && Array.isArray(errorBody.errors)) {
      errors.push(...errorBody.errors);
    }

    // Handle object with field-specific errors
    if (errorBody.errors && typeof errorBody.errors === 'object' && !Array.isArray(errorBody.errors)) {
      Object.entries(errorBody.errors).forEach(([field, fieldErrors]) => {
        if (Array.isArray(fieldErrors)) {
          fieldErrors.forEach((e: string) => errors.push(`${this.formatFieldName(field)}: ${e}`));
        } else if (typeof fieldErrors === 'string') {
          errors.push(`${this.formatFieldName(field)}: ${fieldErrors}`);
        }
      });
    }

    // Handle Errors (capitalized) - common in .NET responses
    if (errorBody.Errors && Array.isArray(errorBody.Errors)) {
      errors.push(...errorBody.Errors);
    }

    return errors;
  }

  private formatFieldName(field: string): string {
    // Convert camelCase or PascalCase to readable format
    return field.replace(/([A-Z])/g, ' $1').replace(/^./, str => str.toUpperCase()).trim();
  }

  private show(notification: Omit<Notification, 'id' | 'expanded'>): void {
    // Deduplicate notifications
    const messageKey = `${notification.type}-${notification.title}-${notification.message}`;
    const now = Date.now();
    const lastShown = this.recentMessages.get(messageKey);
    
    if (lastShown && (now - lastShown) < this.DEDUPE_WINDOW) {
      return; // Skip duplicate notification
    }
    this.recentMessages.set(messageKey, now);

    // Cleanup old entries
    this.recentMessages.forEach((time, key) => {
      if (now - time > this.DEDUPE_WINDOW) {
        this.recentMessages.delete(key);
      }
    });

    const id = `notification-${Date.now()}-${Math.random().toString(36).substr(2, 9)}`;
    const newNotification: Notification = { 
      ...notification, 
      id,
      expanded: false,
      dismissible: notification.dismissible ?? true
    };
    
    this.notifications$.next([...this.notifications$.value, newNotification]);

    if (notification.duration && notification.duration > 0) {
      setTimeout(() => this.dismiss(id), notification.duration);
    }
  }

  dismiss(id: string): void {
    this.notifications$.next(
      this.notifications$.value.filter(n => n.id !== id)
    );
  }

  toggleExpand(id: string): void {
    this.notifications$.next(
      this.notifications$.value.map(n => 
        n.id === id ? { ...n, expanded: !n.expanded } : n
      )
    );
  }

  clear(): void {
    this.notifications$.next([]);
  }
}
