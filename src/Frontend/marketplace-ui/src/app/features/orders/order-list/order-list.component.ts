import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { OrderService } from '../../../core/services/order.service';
import { Order, OrderStatus } from '../../../core/models/models';

@Component({
  selector: 'app-order-list',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './order-list.component.html',
  styleUrl: './order-list.component.scss'
})
export class OrderListComponent implements OnInit {
  orders: Order[] = [];
  filterStatus?: OrderStatus;
  OrderStatus = OrderStatus;

  constructor(private orderService: OrderService) {}

  ngOnInit(): void { this.loadOrders(); }

  loadOrders(): void {
    this.orderService.getMyOrders(1, 20, this.filterStatus).subscribe(result => {
      this.orders = result.items;
    });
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
}
