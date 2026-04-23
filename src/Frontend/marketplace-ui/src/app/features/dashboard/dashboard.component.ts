import { Component, OnInit, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { OrderService } from '../../core/services/order.service';
import { SignalRService } from '../../core/services/signalr.service';
import { User, Order, UserType } from '../../core/models/models';
import { Subscription } from 'rxjs';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss'
})
export class DashboardComponent implements OnInit, OnDestroy {
  currentUser: User | null = null;
  recentOrders: Order[] = [];
  isLoading = true;
  UserType = UserType;
  private subscriptions = new Subscription();

  constructor(
    private authService: AuthService,
    private orderService: OrderService,
    private signalRService: SignalRService
  ) {}

  ngOnInit(): void {
    this.currentUser = this.authService.currentUser;
    this.loadRecentOrders();
    this.signalRService.startConnection();

    // Subscribe to real-time notifications
    this.subscriptions.add(
      this.signalRService.notification$.subscribe(notification => {
        console.log('New notification:', notification);
        // Handle notification (e.g., show toast)
      })
    );

    this.subscriptions.add(
      this.signalRService.orderStatusUpdate$.subscribe(update => {
        // Update order status in list
        const order = this.recentOrders.find(o => o.id === update.orderId);
        if (order) {
          this.loadRecentOrders();
        }
      })
    );
  }

  ngOnDestroy(): void {
    this.subscriptions.unsubscribe();
  }

  loadRecentOrders(): void {
    this.orderService.getMyOrders(1, 5).subscribe({
      next: (result) => {
        this.recentOrders = result.items;
        this.isLoading = false;
      },
      error: () => {
        this.isLoading = false;
      }
    });
  }

  logout(): void {
    this.authService.logout();
  }
}
