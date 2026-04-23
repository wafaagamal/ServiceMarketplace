import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { RegisterDto, UserType } from '../../../core/models/models';
import { HttpErrorResponse } from '@angular/common/http';
import { NotificationService } from '../../../shared/services/notification.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss'
})
export class RegisterComponent {
  formData: RegisterDto = {
    email: '',
    password: '',
    confirmPassword: '',
    firstName: '',
    lastName: '',
    phoneNumber: '',
    userType: UserType.Client
  };
  UserType = UserType;
  isLoading = false;
  errorMessage = '';
  fieldErrors: Record<string, string> = {};

  constructor(
    private authService: AuthService,
    private router: Router,
    private notificationService: NotificationService
  ) {}

  onSubmit(): void {
    this.clearErrors();

    if (this.formData.password !== this.formData.confirmPassword) {
      this.fieldErrors['confirmPassword'] = 'Passwords do not match';
      this.errorMessage = 'Please fix the errors above';
      return;
    }

    this.isLoading = true;

    this.authService.register(this.formData).subscribe({
      next: () => {
        this.notificationService.success('Account Created!', {
          message: `Welcome ${this.formData.firstName}! Your account has been created successfully.`,
          duration: 6000
        });
        this.router.navigate(['/dashboard']);
      },
      error: (error: HttpErrorResponse) => {
        this.isLoading = false;
        this.handleError(error);
      }
    });
  }

  private clearErrors(): void {
    this.errorMessage = '';
    this.fieldErrors = {};
  }

  private handleError(error: HttpErrorResponse): void {
    // Extract field-specific validation errors for inline display
    this.fieldErrors = this.extractFieldErrors(error);
    
    // Set general error message
    if (error.status === 409) {
      this.errorMessage = 'An account with this email already exists.';
      this.fieldErrors['email'] = 'Email is already registered';
    } else if (Object.keys(this.fieldErrors).length > 0) {
      this.errorMessage = 'Please correct the highlighted fields.';
    } else {
      this.errorMessage = this.getSimpleErrorMessage(error);
    }

    // Show toast notification (the error interceptor may also show one for certain errors)
    if (error.status !== 0 && error.status < 500) {
      // Only show toast for client errors that aren't handled globally
      this.notificationService.httpError(error, 'Registration');
    }
  }

  private extractFieldErrors(error: HttpErrorResponse): Record<string, string> {
    const fieldErrors: Record<string, string> = {};
    const errorBody = error.error;

    if (!errorBody) return fieldErrors;

    // Handle object with field-specific errors
    if (errorBody.errors && typeof errorBody.errors === 'object') {
      Object.entries(errorBody.errors).forEach(([field, errors]) => {
        const fieldName = field.charAt(0).toLowerCase() + field.slice(1);
        if (Array.isArray(errors)) {
          fieldErrors[fieldName] = errors[0];
        } else if (typeof errors === 'string') {
          fieldErrors[fieldName] = errors;
        }
      });
    }

    return fieldErrors;
  }

  private getSimpleErrorMessage(error: HttpErrorResponse): string {
    if (error.status === 0) {
      return 'Unable to connect to the server.';
    }
    if (error.status >= 500) {
      return 'A server error occurred. Please try again later.';
    }
    return error.error?.message || 'Registration failed. Please try again.';
  }

  hasFieldError(field: string): boolean {
    return !!this.fieldErrors[field];
  }

  getFieldError(field: string): string {
    return this.fieldErrors[field] || '';
  }
}
