import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { Subject, takeUntil } from 'rxjs';
import { OrderService } from '../../../core/services/order.service';
import { CreateOrderDto } from '../../../core/models/models';
import { NotificationService } from '../../../shared/services/notification.service';
import { MessageQueueService, PaymentRequiredEvent, EmailSentEvent } from '../../../core/services/message-queue.service';
import { PaymentService } from '../../../core/services/payment.service';
import { HttpErrorResponse } from '@angular/common/http';

@Component({
  selector: 'app-create-order',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './create-order.component.html',
  styleUrl: './create-order.component.scss'
})
export class CreateOrderComponent implements OnInit, OnDestroy {
  private destroy$ = new Subject<void>();
  
  order: CreateOrderDto = {
    serviceCategory: '',
    title: '',
    description: '',
    price: 0,
    latitude: 0,
    longitude: 0,
    address: ''
  };
  isLoading = false;
  errorMessage = '';
  fieldErrors: string[] = [];
  validationErrors: Record<string, string> = {};
  locationStatus = '';
  locationObtained = false;
  
  // Payment state
  pendingPayment: PaymentRequiredEvent | null = null;
  isProcessingPayment = false;

  constructor(
    private orderService: OrderService,
    private router: Router,
    private notificationService: NotificationService,
    private messageQueueService: MessageQueueService,
    private paymentService: PaymentService
  ) {}

  ngOnInit(): void {
    this.getLocation();
    this.connectToMessageQueue();
    this.subscribeToQueueEvents();
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  /**
   * Connect to RabbitMQ message queue
   */
  private connectToMessageQueue(): void {
    this.messageQueueService.connect();
  }

  /**
   * Subscribe to queue events for real-time updates
   */
  private subscribeToQueueEvents(): void {
    // Listen for payment required events
    this.messageQueueService.paymentRequired$
      .pipe(takeUntil(this.destroy$))
      .subscribe(event => this.handlePaymentRequired(event));

    // Listen for email sent confirmations
    this.messageQueueService.emailSent$
      .pipe(takeUntil(this.destroy$))
      .subscribe(event => this.handleEmailSent(event));

    // Listen for order accepted events
    this.messageQueueService.orderAccepted$
      .pipe(takeUntil(this.destroy$))
      .subscribe(event => {
        this.notificationService.success('Order Accepted!', {
          message: `${event.providerName} has accepted your order and is on the way.`,
          duration: 8000
        });
      });

    // Listen for payment completion
    this.paymentService.paymentCompleted$
      .pipe(takeUntil(this.destroy$))
      .subscribe(result => {
        this.isProcessingPayment = false;
        this.pendingPayment = null;
        this.notificationService.success('Payment Successful!', {
          message: 'Your payment has been processed. A receipt will be sent to your email.',
          duration: 6000
        });
      });

    this.paymentService.paymentFailed$
      .pipe(takeUntil(this.destroy$))
      .subscribe(result => {
        this.isProcessingPayment = false;
        this.notificationService.error('Payment Failed', {
          message: result.errorMessage || 'Please try again or use a different payment method.',
          duration: 8000
        });
      });
  }

  /**
   * Handle payment required event from queue
   */
  private handlePaymentRequired(event: PaymentRequiredEvent): void {
    this.pendingPayment = event;
    this.notificationService.info('Payment Required', {
      message: `Please complete payment of ${event.currency} ${event.amount.toFixed(2)} for your order.`,
      duration: 10000,
      action: {
        label: 'Pay Now',
        callback: () => this.processPayment(event),
        primary: true
      }
    });
  }

  /**
   * Handle email sent confirmation from queue
   */
  private handleEmailSent(event: EmailSentEvent): void {
    const emailTypeMessages: Record<string, string> = {
      'order_confirmation': 'Order confirmation email has been sent to your inbox.',
      'payment_receipt': 'Payment receipt has been sent to your email.',
      'order_accepted': 'You\'ve received an email that your order was accepted.',
      'order_completed': 'Order completion confirmation sent to your email.'
    };

    const message = emailTypeMessages[event.emailType] || 'Email notification sent.';
    this.notificationService.info('Email Sent', message);
  }

  /**
   * Process payment for an order
   */
  processPayment(paymentEvent: PaymentRequiredEvent): void {
    this.isProcessingPayment = true;

    if (paymentEvent.paymentUrl) {
      // Open payment in popup if URL provided
      this.paymentService.openPaymentPopup(paymentEvent.paymentUrl, paymentEvent.orderId);
    } else {
      // Initiate payment via API
      this.paymentService.initiatePayment({
        orderId: paymentEvent.orderId,
        amount: paymentEvent.amount,
        returnUrl: window.location.href
      }).subscribe({
        next: (intent) => {
          if (intent.clientSecret) {
            // Handle Stripe-style payment (would integrate with Stripe.js)
            this.notificationService.info('Redirecting to payment...', 'Please complete your payment.');
            // For now, redirect to a payment page
            this.router.navigate(['/payment', intent.id]);
          }
        },
        error: (error) => {
          this.isProcessingPayment = false;
          this.notificationService.error('Payment Error', 'Failed to initiate payment. Please try again.');
        }
      });
    }
  }

  /**
   * Manually trigger payment for pending payment
   */
  payNow(): void {
    if (this.pendingPayment) {
      this.processPayment(this.pendingPayment);
    }
  }

  private getLocation(): void {
    if (navigator.geolocation) {
      this.locationStatus = 'Getting your location...';
      navigator.geolocation.getCurrentPosition(
        pos => {
          this.order.latitude = pos.coords.latitude;
          this.order.longitude = pos.coords.longitude;
          this.locationStatus = 'Location obtained ✓';
          this.locationObtained = true;
        },
        error => {
          this.locationStatus = 'Location unavailable - providers will use address only';
          this.locationObtained = false;
        }
      );
    }
  }

  onSubmit(): void {
    this.clearErrors();
    
    // Client-side validation
    if (!this.validateForm()) {
      return;
    }

    this.isLoading = true;
    this.orderService.createOrder(this.order).subscribe({
      next: (order) => {
        // Subscribe to this order's queue events for real-time updates
        this.messageQueueService.subscribeToOrder(order.id);
        
        this.notificationService.success('Order Created!', {
          message: `Your order "${this.order.title}" has been posted. You'll receive a confirmation email shortly.`,
          duration: 6000
        });
        
        // Navigate to order detail page
        this.router.navigate(['/orders', order.id]);
      },
      error: (error: HttpErrorResponse) => {
        this.isLoading = false;
        this.handleError(error);
      }
    });
  }

  private validateForm(): boolean {
    if (!this.order.serviceCategory) {
      this.validationErrors['serviceCategory'] = 'Please select a category';
    }
    if (!this.order.title || this.order.title.length < 3) {
      this.validationErrors['title'] = 'Title must be at least 3 characters';
    }
    if (this.order.price <= 0) {
      this.validationErrors['price'] = 'Budget must be greater than 0';
    }
    if (!this.order.address) {
      this.validationErrors['address'] = 'Address is required';
    }

    if (Object.keys(this.validationErrors).length > 0) {
      this.errorMessage = 'Please fix the errors below';
      return false;
    }
    return true;
  }

  private clearErrors(): void {
    this.errorMessage = '';
    this.fieldErrors = [];
    this.validationErrors = {};
  }

  private handleError(error: HttpErrorResponse): void {
    // Extract field-specific validation errors
    this.extractFieldErrors(error);

    // Set general error message
    if (Object.keys(this.validationErrors).length > 0 || this.fieldErrors.length > 0) {
      this.errorMessage = 'Please correct the errors below.';
    } else {
      this.errorMessage = this.getSimpleErrorMessage(error);
    }

    // Show toast for non-validation errors
    if (error.status !== 400 && error.status !== 422) {
      this.notificationService.httpError(error, 'Order');
    }
  }

  private extractFieldErrors(error: HttpErrorResponse): void {
    const errorBody = error.error;
    if (!errorBody) return;

    // Handle object with field-specific errors
    if (errorBody.errors && typeof errorBody.errors === 'object') {
      Object.entries(errorBody.errors).forEach(([field, errors]) => {
        const fieldName = field.charAt(0).toLowerCase() + field.slice(1);
        if (Array.isArray(errors)) {
          this.validationErrors[fieldName] = errors[0];
          this.fieldErrors.push(...errors);
        } else if (typeof errors === 'string') {
          this.validationErrors[fieldName] = errors;
          this.fieldErrors.push(errors);
        }
      });
    }

    // Handle Errors array
    if (errorBody.Errors && Array.isArray(errorBody.Errors)) {
      this.fieldErrors.push(...errorBody.Errors);
    }
  }

  private getSimpleErrorMessage(error: HttpErrorResponse): string {
    if (error.status === 0) {
      return 'Unable to connect to the server. Please check your connection.';
    }
    if (error.status >= 500) {
      return 'A server error occurred. Please try again later.';
    }
    return error.error?.message || 'Failed to create order. Please try again.';
  }

  hasFieldError(field: string): boolean {
    return !!this.validationErrors[field];
  }

  getFieldError(field: string): string {
    return this.validationErrors[field] || '';
  }
}
