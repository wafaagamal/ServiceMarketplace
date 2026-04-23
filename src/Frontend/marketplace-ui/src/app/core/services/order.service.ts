import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Order, CreateOrderDto, PagedResult, OrderStatus } from '../models/models';

@Injectable({
  providedIn: 'root'
})
export class OrderService {
  private readonly apiUrl = `${environment.apiUrl}/orders`;

  constructor(private http: HttpClient) {}

  getOrders(
    page: number = 1,
    pageSize: number = 10,
    status?: OrderStatus,
    serviceCategory?: string
  ): Observable<PagedResult<Order>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (status !== undefined) {
      params = params.set('status', status.toString());
    }
    if (serviceCategory) {
      params = params.set('serviceCategory', serviceCategory);
    }

    return this.http.get<PagedResult<Order>>(this.apiUrl, { params });
  }

  getMyOrders(
    page: number = 1,
    pageSize: number = 10,
    status?: OrderStatus
  ): Observable<PagedResult<Order>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (status !== undefined) {
      params = params.set('status', status.toString());
    }

    return this.http.get<PagedResult<Order>>(`${this.apiUrl}/my-orders`, { params });
  }

  getOrder(id: string): Observable<Order> {
    return this.http.get<Order>(`${this.apiUrl}/${id}`);
  }

  createOrder(data: CreateOrderDto): Observable<Order> {
    return this.http.post<Order>(this.apiUrl, data);
  }

  updateOrderStatus(id: string, newStatus: OrderStatus): Observable<Order> {
    return this.http.put<Order>(`${this.apiUrl}/${id}/status`, { newStatus });
  }

  acceptOrder(id: string): Observable<Order> {
    return this.http.post<Order>(`${this.apiUrl}/${id}/accept`, {});
  }

  getOrderHistory(id: string): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/${id}/history`);
  }
}
