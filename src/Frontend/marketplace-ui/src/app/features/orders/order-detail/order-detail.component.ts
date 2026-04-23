import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { OrderService } from '../../../core/services/order.service';
import { SignalRService } from '../../../core/services/signalr.service';
import { AuthService } from '../../../core/services/auth.service';
import { Order, OrderStatus, UserType } from '../../../core/models/models';
import { Subscription } from 'rxjs';
import { NotificationService } from '../../../shared/services/notification.service';
import { HttpErrorResponse } from '@angular/common/http';

@Component({
  selector: 'app-order-detail',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './order-detail.component.html',
  styleUrl: './order-detail.component.scss'
})
export class OrderDetailComponent implements OnInit, OnDestroy {
  order?: Order;
  OrderStatus = OrderStatus;
  isLoading = false;
  isProcessing = false;
  loadError?: { title: string; message: string; canRetry: boolean };
  private orderId = '';
  private sub = new Subscription();

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private orderService: OrderService,
    private signalRService: SignalRService,
    private authService: AuthService,
    private notificationService: NotificationService
  ) {}

  ngOnInit(): void {
    this.orderId = this.route.snapshot.paramMap.get('id')!;
    this.loadOrder(this.orderId);
    this.signalRService.subscribeToOrder(this.orderId);

    this.sub.add(this.signalRService.orderStatusUpdate$.subscribe(update => {
      if (this.order && update.orderId === this.order.id) {
        this.notificationService.info('Order Updated', {
          message: `Status changed to ${this.formatStatusFromAny(update.status)}`,
          duration: 5000
        });
        this.loadOrder(this.order.id);
      }
    }));
  }

  ngOnDestroy(): void {
    if (this.order) this.signalRService.unsubscribeFromOrder(this.order.id);
    this.sub.unsubscribe();
  }

  loadOrder(id: string): void {
    this.isLoading = true;
    this.loadError = undefined;
    
    this.orderService.getOrder(id).subscribe({
      next: order => {
        this.order = order;
        this.isLoading = false;
      },
      error: (error: HttpErrorResponse) => {
        this.isLoading = false;
        this.loadError = this.getLoadError(error);
      }
    });
  }

  private getLoadError(error: HttpErrorResponse): { title: string; message: string; canRetry: boolean } {
    switch (error.status) {
      case 0:
        return {
          title: 'Connection Failed',
          message: 'Unable to connect to the server. Please check your connection and try again.',
          canRetry: true
        };
      case 404:
        return {
          title: 'Order Not Found',
          message: 'This order may have been deleted or doesn\'t exist.',
          canRetry: false
        };
      case 403:
        return {
          title: 'Access Denied',
          message: 'You don\'t have permission to view this order.',
          canRetry: false
        };
      default:
        return {
          title: 'Failed to Load',
          message: error.error?.message || 'An error occurred while loading the order.',
          canRetry: true
        };
    }
  }

  retryLoad(): void {
    this.loadOrder(this.orderId);
  }

  goBack(): void {
    this.router.navigate(['/orders']);
  }

  formatStatus(status: OrderStatus): string {
    const statusNames: Record<OrderStatus, string> = {
      [OrderStatus.Pending]: 'Pending',
      [OrderStatus.Accepted]: 'Accepted',
      [OrderStatus.InProgress]: 'In Progress',
      [OrderStatus.Completed]: 'Completed',
      [OrderStatus.Cancelled]: 'Cancelled',
      [OrderStatus.Disputed]: 'Disputed'
    };
    return statusNames[status] || 'Unknown';
  }

  formatStatusFromAny(status: string | OrderStatus): string {
    if (typeof status === 'string') {
      return status === 'InProgress' ? 'In Progress' : status;
    }
    return this.formatStatus(status);
  }

  getStatusClass(status: OrderStatus): string {
    const classNames: Record<OrderStatus, string> = {
      [OrderStatus.Pending]: 'pending',
      [OrderStatus.Accepted]: 'accepted',
      [OrderStatus.InProgress]: 'inprogress',
      [OrderStatus.Completed]: 'completed',
      [OrderStatus.Cancelled]: 'cancelled',
      [OrderStatus.Disputed]: 'disputed'
    };
    return classNames[status] || 'unknown';
  }

  get canAccept(): boolean {
    const user = this.authService.currentUser;
    return !!user && user.userType === UserType.Provider && this.order?.status === OrderStatus.Pending && !this.order?.providerId;
  }

  get canUpdateStatus(): boolean {
    const user = this.authService.currentUser;
    return !!user && this.order?.providerId === user.id;
  }

  get isOwner(): boolean {
    const user = this.authService.currentUser;
    return !!user && this.order?.clientId === user.id;
  }

  cancelOrder(): void {
    if (!this.order || this.isProcessing) return;
    
    if (!confirm('Are you sure you want to cancel this order?')) {
      return;
    }

    this.isProcessing = true;
    this.orderService.updateOrderStatus(this.order.id, OrderStatus.Cancelled).subscribe({
      next: order => {
        this.order = order;
        this.isProcessing = false;
        this.notificationService.success('Order Cancelled', {
          message: 'Your order has been cancelled.',
          duration: 5000
        });
      },
      error: (error: HttpErrorResponse) => {
        this.isProcessing = false;
        this.notificationService.httpError(error, 'Order');
      }
    });
  }

  acceptOrder(): void {
    if (!this.order || this.isProcessing) return;
    
    this.isProcessing = true;
    this.orderService.acceptOrder(this.order.id).subscribe({
      next: order => {
        this.order = order;
        this.isProcessing = false;
        this.notificationService.success('Order Accepted!', {
          message: 'You have successfully accepted this order. The client has been notified.',
          duration: 5000
        });
      },
      error: (error: HttpErrorResponse) => {
        this.isProcessing = false;
        this.notificationService.httpError(error, 'Order');
      }
    });
  }

  updateStatus(status: OrderStatus): void {
    if (!this.order || this.isProcessing) return;
    
    this.isProcessing = true;
    this.orderService.updateOrderStatus(this.order.id, status).subscribe({
      next: order => {
        this.order = order;
        this.isProcessing = false;
        
        const messages: Record<OrderStatus, { title: string; message: string }> = {
          [OrderStatus.Pending]: { title: 'Status Updated', message: 'Order is now pending.' },
          [OrderStatus.Accepted]: { title: 'Status Updated', message: 'Order has been accepted.' },
          [OrderStatus.InProgress]: { title: 'Work Started', message: 'The client has been notified that work has begun.' },
          [OrderStatus.Completed]: { title: 'Order Completed!', message: 'Great job! The order has been marked as complete.' },
          [OrderStatus.Cancelled]: { title: 'Order Cancelled', message: 'The order has been cancelled.' },
          [OrderStatus.Disputed]: { title: 'Order Disputed', message: 'The order is now under dispute.' }
        };
        
        const msg = messages[status];
        this.notificationService.success(msg.title, { message: msg.message });
      },
      error: (error: HttpErrorResponse) => {
        this.isProcessing = false;
        this.notificationService.httpError(error, 'Order Status');
      }
    });
  }
}
