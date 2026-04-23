export enum UserType {
  Client = 1,
  Provider = 2
}

export enum OrderStatus {
  Pending = 1,
  Accepted = 2,
  InProgress = 3,
  Completed = 4,
  Cancelled = 5,
  Disputed = 6
}

export interface User {
  id: string;
  email: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string;
  userType: UserType;
  rating: number;
  totalReviews: number;
  isActive: boolean;
  latitude?: number;
  longitude?: number;
  serviceCategories?: string[];
}

export interface Order {
  id: string;
  clientId: string;
  providerId?: string;
  serviceCategory: string;
  title: string;
  description: string;
  price: number;
  status: OrderStatus;
  latitude: number;
  longitude: number;
  address: string;
  createdAt: Date;
  scheduledAt?: Date;
  acceptedAt?: Date;
  startedAt?: Date;
  completedAt?: Date;
  cancelledAt?: Date;
  cancellationReason?: string;
}

export interface CreateOrderDto {
  serviceCategory: string;
  title: string;
  description: string;
  price: number;
  latitude: number;
  longitude: number;
  address: string;
  scheduledAt?: Date;
  providerId?: string;
}

export interface LoginDto {
  email: string;
  password: string;
}

export interface RegisterDto {
  email: string;
  password: string;
  confirmPassword: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string;
  userType: UserType;
}

export interface TokenDto {
  accessToken: string;
  refreshToken: string;
  expiresAt: Date;
  user: User;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface Notification {
  id: string;
  userId: string;
  type: string;
  title: string;
  message: string;
  data?: { [key: string]: string };
  isRead: boolean;
  createdAt: Date;
  readAt?: Date;
}
