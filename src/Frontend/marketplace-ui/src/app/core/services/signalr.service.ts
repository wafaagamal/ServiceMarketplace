import { Injectable } from '@angular/core';
import { BehaviorSubject, Subject } from 'rxjs';
import * as signalR from '@microsoft/signalr';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';
import { Notification } from '../models/models';

export interface OrderStatusUpdate {
  orderId: string;
  status: string;
  providerId?: string;
  updatedAt: Date;
}

export interface LocationUpdate {
  providerId: string;
  orderId: string;
  latitude: number;
  longitude: number;
  timestamp: Date;
}

export interface NewOrderNearby {
  orderId: string;
  title: string;
  serviceCategory: string;
  price: number;
  latitude: number;
  longitude: number;
  address: string;
}

@Injectable({
  providedIn: 'root'
})
export class SignalRService {
  private hubConnection?: signalR.HubConnection;
  private connectionState = new BehaviorSubject<signalR.HubConnectionState>(
    signalR.HubConnectionState.Disconnected
  );

  // Event subjects
  notification$ = new Subject<Notification>();
  orderStatusUpdate$ = new Subject<OrderStatusUpdate>();
  locationUpdate$ = new Subject<LocationUpdate>();
  newOrderNearby$ = new Subject<NewOrderNearby>();

  connectionState$ = this.connectionState.asObservable();

  constructor(private authService: AuthService) {}

  async startConnection(): Promise<void> {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      return;
    }

    const token = this.authService.getToken();
    if (!token) {
      console.warn('No token available for SignalR connection');
      return;
    }

    this.hubConnection = new signalR.HubConnectionBuilder()
      .withUrl(environment.signalRUrl, {
        accessTokenFactory: () => token
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 30000])
      .configureLogging(signalR.LogLevel.Information)
      .build();

    this.registerHandlers();
    this.registerConnectionEvents();

    try {
      await this.hubConnection.start();
      console.log('SignalR Connected');
      this.connectionState.next(signalR.HubConnectionState.Connected);
    } catch (err) {
      console.error('Error connecting to SignalR:', err);
      this.connectionState.next(signalR.HubConnectionState.Disconnected);
    }
  }

  async stopConnection(): Promise<void> {
    if (this.hubConnection) {
      await this.hubConnection.stop();
      this.connectionState.next(signalR.HubConnectionState.Disconnected);
    }
  }

  async subscribeToOrder(orderId: string): Promise<void> {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('SubscribeToOrder', orderId);
    }
  }

  async unsubscribeFromOrder(orderId: string): Promise<void> {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('UnsubscribeFromOrder', orderId);
    }
  }

  async subscribeToArea(latitude: number, longitude: number, radiusKm: number): Promise<void> {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('SubscribeToArea', latitude, longitude, radiusKm);
    }
  }

  async broadcastLocation(orderId: string, latitude: number, longitude: number): Promise<void> {
    if (this.hubConnection?.state === signalR.HubConnectionState.Connected) {
      await this.hubConnection.invoke('BroadcastLocation', orderId, latitude, longitude);
    }
  }

  private registerHandlers(): void {
    if (!this.hubConnection) return;

    this.hubConnection.on('ReceiveNotification', (notification: Notification) => {
      this.notification$.next(notification);
    });

    this.hubConnection.on('OrderStatusUpdate', (update: OrderStatusUpdate) => {
      this.orderStatusUpdate$.next(update);
    });

    this.hubConnection.on('ProviderLocationUpdate', (update: LocationUpdate) => {
      this.locationUpdate$.next(update);
    });

    this.hubConnection.on('NewOrderNearby', (order: NewOrderNearby) => {
      this.newOrderNearby$.next(order);
    });
  }

  private registerConnectionEvents(): void {
    if (!this.hubConnection) return;

    this.hubConnection.onreconnecting(() => {
      console.log('SignalR Reconnecting...');
      this.connectionState.next(signalR.HubConnectionState.Reconnecting);
    });

    this.hubConnection.onreconnected(() => {
      console.log('SignalR Reconnected');
      this.connectionState.next(signalR.HubConnectionState.Connected);
    });

    this.hubConnection.onclose(() => {
      console.log('SignalR Disconnected');
      this.connectionState.next(signalR.HubConnectionState.Disconnected);
    });
  }
}
