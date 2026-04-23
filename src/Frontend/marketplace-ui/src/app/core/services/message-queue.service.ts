import { Injectable, OnDestroy } from '@angular/core';
import { Client, IMessage, StompSubscription } from '@stomp/stompjs';
import { BehaviorSubject, Subject } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';

// Message types from RabbitMQ
export interface OrderCreatedEvent {
  orderId: string;
  clientId: string;
  clientEmail: string;
  title: string;
  price: number;
  serviceCategory: string;
  address: string;
  createdAt: Date;
}

export interface PaymentRequiredEvent {
  orderId: string;
  amount: number;
  currency: string;
  paymentUrl: string;
  expiresAt: Date;
}

export interface EmailSentEvent {
  orderId: string;
  recipientEmail: string;
  emailType: 'order_confirmation' | 'payment_receipt' | 'order_accepted' | 'order_completed';
  sentAt: Date;
}

export interface OrderAcceptedEvent {
  orderId: string;
  providerId: string;
  providerName: string;
  estimatedArrival?: Date;
}

export type QueueEventType = 
  | 'order.created'
  | 'payment.required'
  | 'email.sent'
  | 'order.accepted'
  | 'order.completed'
  | 'payment.success'
  | 'payment.failed';

export interface QueueMessage<T = unknown> {
  eventType: QueueEventType;
  timestamp: Date;
  correlationId: string;
  payload: T;
}

@Injectable({
  providedIn: 'root'
})
export class MessageQueueService implements OnDestroy {
  private client?: Client;
  private subscriptions: Map<string, StompSubscription> = new Map();
  
  // Connection state
  private connectionState = new BehaviorSubject<'disconnected' | 'connecting' | 'connected' | 'error'>('disconnected');
  connectionState$ = this.connectionState.asObservable();

  // Event streams
  orderCreated$ = new Subject<OrderCreatedEvent>();
  paymentRequired$ = new Subject<PaymentRequiredEvent>();
  emailSent$ = new Subject<EmailSentEvent>();
  orderAccepted$ = new Subject<OrderAcceptedEvent>();
  
  // Generic message stream for custom handling
  message$ = new Subject<QueueMessage>();

  constructor(private authService: AuthService) {}

  /**
   * Connect to RabbitMQ via Web STOMP
   */
  connect(): void {
    if (this.client?.connected) {
      console.log('MessageQueue: Already connected');
      return;
    }

    const user = this.authService.currentUser;
    if (!user) {
      console.warn('MessageQueue: No authenticated user');
      return;
    }

    this.connectionState.next('connecting');

    this.client = new Client({
      brokerURL: environment.rabbitMQUrl,
      connectHeaders: {
        login: environment.rabbitMQUser || 'guest',
        passcode: environment.rabbitMQPassword || 'guest'
      },
      debug: (str) => {
        if (!environment.production) {
          console.log('STOMP: ' + str);
        }
      },
      reconnectDelay: 5000,
      heartbeatIncoming: 4000,
      heartbeatOutgoing: 4000,

      onConnect: () => {
        console.log('MessageQueue: Connected');
        this.connectionState.next('connected');
        this.subscribeToUserQueues(user.id);
      },

      onDisconnect: () => {
        console.log('MessageQueue: Disconnected');
        this.connectionState.next('disconnected');
      },

      onStompError: (frame) => {
        console.error('MessageQueue: STOMP error', frame.headers['message']);
        this.connectionState.next('error');
      },

      onWebSocketError: (event) => {
        console.error('MessageQueue: WebSocket error', event);
        this.connectionState.next('error');
      }
    });

    this.client.activate();
  }

  /**
   * Disconnect from RabbitMQ
   */
  disconnect(): void {
    this.subscriptions.forEach(sub => sub.unsubscribe());
    this.subscriptions.clear();
    
    if (this.client) {
      this.client.deactivate();
      this.client = undefined;
    }
    
    this.connectionState.next('disconnected');
  }

  /**
   * Subscribe to user-specific queues
   */
  private subscribeToUserQueues(userId: string): void {
    // Subscribe to user's order events queue
    this.subscribeToQueue(`/queue/user.${userId}.orders`, (message) => {
      this.handleMessage(message);
    });

    // Subscribe to user's notifications queue
    this.subscribeToQueue(`/queue/user.${userId}.notifications`, (message) => {
      this.handleMessage(message);
    });

    // Subscribe to user's payment events queue
    this.subscribeToQueue(`/queue/user.${userId}.payments`, (message) => {
      this.handleMessage(message);
    });
  }

  /**
   * Subscribe to a specific order's events
   */
  subscribeToOrder(orderId: string): void {
    const destination = `/topic/order.${orderId}`;
    if (this.subscriptions.has(destination)) {
      return; // Already subscribed
    }

    this.subscribeToQueue(destination, (message) => {
      this.handleMessage(message);
    });
  }

  /**
   * Unsubscribe from an order's events
   */
  unsubscribeFromOrder(orderId: string): void {
    const destination = `/topic/order.${orderId}`;
    const subscription = this.subscriptions.get(destination);
    if (subscription) {
      subscription.unsubscribe();
      this.subscriptions.delete(destination);
    }
  }

  /**
   * Subscribe to a queue/topic
   */
  private subscribeToQueue(destination: string, callback: (message: IMessage) => void): void {
    if (!this.client?.connected) {
      console.warn('MessageQueue: Cannot subscribe - not connected');
      return;
    }

    const subscription = this.client.subscribe(destination, callback);
    this.subscriptions.set(destination, subscription);
    console.log(`MessageQueue: Subscribed to ${destination}`);
  }

  /**
   * Handle incoming messages and dispatch to appropriate subjects
   */
  private handleMessage(stompMessage: IMessage): void {
    try {
      const message: QueueMessage = JSON.parse(stompMessage.body);
      message.timestamp = new Date(message.timestamp);

      // Emit to generic stream
      this.message$.next(message);

      // Dispatch to specific event streams
      switch (message.eventType) {
        case 'order.created':
          this.orderCreated$.next(message.payload as OrderCreatedEvent);
          break;

        case 'payment.required':
          this.paymentRequired$.next(message.payload as PaymentRequiredEvent);
          break;

        case 'email.sent':
          this.emailSent$.next(message.payload as EmailSentEvent);
          break;

        case 'order.accepted':
          this.orderAccepted$.next(message.payload as OrderAcceptedEvent);
          break;

        default:
          console.log('MessageQueue: Unhandled event type:', message.eventType);
      }

      // Acknowledge the message
      stompMessage.ack();
    } catch (error) {
      console.error('MessageQueue: Error parsing message', error);
      stompMessage.nack();
    }
  }

  ngOnDestroy(): void {
    this.disconnect();
  }
}
