import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink, ActivatedRoute } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { LoginDto } from '../../../core/models/models';
import { HttpErrorResponse } from '@angular/common/http';
import { NotificationService } from '../../../shared/services/notification.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss'
})
export class LoginComponent implements OnInit {
  credentials: LoginDto = {
    email: '',
    password: ''
  };
  isLoading = false;
  errorMessage = '';
  returnUrl = '/dashboard';

  constructor(
    private authService: AuthService,
    private router: Router,
    private route: ActivatedRoute,
    private notificationService: NotificationService
  ) {}

  ngOnInit(): void {
    // Check for return URL and session expired reason
    this.returnUrl = this.route.snapshot.queryParams['returnUrl'] || '/dashboard';
    const reason = this.route.snapshot.queryParams['reason'];
    
    if (reason === 'session_expired') {
      this.errorMessage = 'Your session has expired. Please sign in again.';
    }
  }

  onSubmit(): void {
    this.errorMessage = '';

    if (!this.credentials.email || !this.credentials.password) {
      this.errorMessage = 'Please enter your email and password.';
      return;
    }

    this.isLoading = true;

    this.authService.login(this.credentials).subscribe({
      next: () => {
        this.notificationService.success('Welcome Back!', {
          message: 'You have successfully signed in.',
          duration: 4000
        });
        this.router.navigate([this.returnUrl]);
      },
      error: (error: HttpErrorResponse) => {
        this.isLoading = false;
        this.handleError(error);
      }
    });
  }

  private handleError(error: HttpErrorResponse): void {
    // Set inline error message based on status
    switch (error.status) {
      case 0:
        this.errorMessage = 'Unable to connect to the server. Please check your connection.';
        break;
      case 401:
        this.errorMessage = 'Invalid email or password. Please try again.';
        // Don't show toast for 401 on login - inline message is enough
        break;
      case 403:
        this.errorMessage = 'Your account has been disabled. Please contact support.';
        this.notificationService.error('Account Disabled', {
          message: 'Your account access has been restricted.',
          details: ['Contact support if you believe this is an error']
        });
        break;
      case 429:
        this.errorMessage = 'Too many login attempts. Please wait a moment and try again.';
        this.notificationService.warning('Too Many Attempts', {
          message: 'Please wait before trying again.',
          duration: 10000
        });
        break;
      default:
        if (error.status >= 500) {
          this.errorMessage = 'A server error occurred. Please try again later.';
          // Server errors are handled by the global interceptor
        } else {
          this.errorMessage = error.error?.message || 'Login failed. Please try again.';
          this.notificationService.httpError(error, 'Login');
        }
    }
  }
}
