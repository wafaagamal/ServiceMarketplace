import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, Subject } from 'rxjs';
import { environment } from '../../../environments/environment';

export interface PaymentIntent {
  id: string;
  orderId: string;
  amount: number;
  currency: string;
  clientSecret: string;
  status: PaymentStatus;
  createdAt: Date;
  expiresAt: Date;
}

export interface PaymentResult {
  success: boolean;
  paymentId: string;
  orderId: string;
  transactionId?: string;
  errorMessage?: string;
}

export interface PaymentMethod {
  id: string;
  type: 'card' | 'bank_transfer' | 'wallet';
  last4?: string;
  brand?: string;
  isDefault: boolean;
}

export type PaymentStatus = 
  | 'pending'
  | 'processing'
  | 'succeeded'
  | 'failed'
  | 'cancelled'
  | 'refunded';

export interface InitiatePaymentDto {
  orderId: string;
  amount: number;
  paymentMethodId?: string;
  returnUrl?: string;
}

@Injectable({
  providedIn: 'root'
})
export class PaymentService {
  private readonly apiUrl = `${environment.apiUrl}/payments`;

  // Payment events
  paymentCompleted$ = new Subject<PaymentResult>();
  paymentFailed$ = new Subject<PaymentResult>();

  constructor(private http: HttpClient) {}

  /**
   * Create a payment intent for an order
   */
  createPaymentIntent(orderId: string, amount: number): Observable<PaymentIntent> {
    return this.http.post<PaymentIntent>(`${this.apiUrl}/intent`, {
      orderId,
      amount
    });
  }

  /**
   * Initiate payment for an order
   */
  initiatePayment(dto: InitiatePaymentDto): Observable<PaymentIntent> {
    return this.http.post<PaymentIntent>(`${this.apiUrl}/initiate`, dto);
  }

  /**
   * Confirm a payment
   */
  confirmPayment(paymentIntentId: string, paymentMethodId: string): Observable<PaymentResult> {
    return this.http.post<PaymentResult>(`${this.apiUrl}/${paymentIntentId}/confirm`, {
      paymentMethodId
    });
  }

  /**
   * Get payment status
   */
  getPaymentStatus(paymentIntentId: string): Observable<PaymentIntent> {
    return this.http.get<PaymentIntent>(`${this.apiUrl}/${paymentIntentId}`);
  }

  /**
   * Get payment history for current user
   */
  getPaymentHistory(): Observable<PaymentIntent[]> {
    return this.http.get<PaymentIntent[]>(`${this.apiUrl}/history`);
  }

  /**
   * Get saved payment methods
   */
  getPaymentMethods(): Observable<PaymentMethod[]> {
    return this.http.get<PaymentMethod[]>(`${this.apiUrl}/methods`);
  }

  /**
   * Process payment via external URL (redirect flow)
   */
  redirectToPayment(paymentUrl: string): void {
    window.location.href = paymentUrl;
  }

  /**
   * Open payment in a popup window
   */
  openPaymentPopup(paymentUrl: string, orderId: string): Window | null {
    const width = 500;
    const height = 600;
    const left = (window.innerWidth - width) / 2;
    const top = (window.innerHeight - height) / 2;

    const popup = window.open(
      paymentUrl,
      `payment_${orderId}`,
      `width=${width},height=${height},left=${left},top=${top},resizable=yes,scrollbars=yes`
    );

    if (popup) {
      // Listen for payment completion message from popup
      const messageHandler = (event: MessageEvent) => {
        if (event.data?.type === 'payment_complete') {
          const result: PaymentResult = event.data.payload;
          if (result.success) {
            this.paymentCompleted$.next(result);
          } else {
            this.paymentFailed$.next(result);
          }
          window.removeEventListener('message', messageHandler);
          popup.close();
        }
      };
      window.addEventListener('message', messageHandler);
    }

    return popup;
  }

  /**
   * Cancel a pending payment
   */
  cancelPayment(paymentIntentId: string): Observable<void> {
    return this.http.post<void>(`${this.apiUrl}/${paymentIntentId}/cancel`, {});
  }

  /**
   * Request refund for a payment
   */
  requestRefund(paymentId: string, reason?: string): Observable<PaymentResult> {
    return this.http.post<PaymentResult>(`${this.apiUrl}/${paymentId}/refund`, {
      reason
    });
  }
}
