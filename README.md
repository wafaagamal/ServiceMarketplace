# Service Marketplace - Microservices Architecture

A full-stack service marketplace platform (similar to Uber/freelancing) built with .NET Core microservices, Angular, and modern DevOps practices.

## Architecture Overview

```
┌─────────────┐     ┌──────────────────────────────────────────────────┐
│   Angular   │────▶│              API Gateway (YARP)                  │
│  Frontend   │     │                 Port: 5000                       │
└─────────────┘     └──────────────────────────────────────────────────┘
                                         │
           ┌─────────────────────────────┼─────────────────────────────┐
           │                             │                             │
           ▼                             ▼                             ▼
   ┌───────────────┐           ┌───────────────┐           ┌───────────────┐
   │  Identity API │           │   Users API   │           │  Orders API   │
   │   Port: 5001  │           │   Port: 5002  │◀──gRPC───▶│   Port: 5003  │
   └───────────────┘           └───────────────┘           └───────────────┘
           │                             │                             │
           │                             │                             │
           └─────────────────────────────┼─────────────────────────────┘
                                         │
                              ┌──────────┴──────────┐
                              │                     │
                              ▼                     ▼
                    ┌─────────────────┐   ┌─────────────────┐
                    │    RabbitMQ     │   │ Notifications   │
                    │  Message Broker │──▶│  API (SignalR)  │
                    └─────────────────┘   │   Port: 5004    │
                                          └─────────────────┘
```

## Technology Stack

### Backend
- **.NET 8** - Core framework
- **Entity Framework Core** - ORM with SQL Server
- **ASP.NET Core Identity** - Authentication
- **JWT Tokens** - Authorization
- **gRPC** - Inter-service communication
- **RabbitMQ** - Message broker for async events
- **SignalR** - Real-time notifications
- **YARP** - Reverse proxy/API Gateway

### Frontend
- **Angular 17** - SPA framework
- **TypeScript** - Type-safe JavaScript
- **SCSS** - Styling
- **SignalR Client** - Real-time updates

### Infrastructure
- **SQL Server** - Database
- **RabbitMQ** - Message queue
- **Docker** - Containerization
- **Kubernetes** - Orchestration

## Project Structure

```
ServiceMarketplace/
├── src/
│   ├── Services/
│   │   ├── ApiGateway/       # YARP-based API Gateway
│   │   ├── Identity/         # Authentication & Authorization
│   │   ├── Users/            # User management with gRPC
│   │   ├── Orders/           # Order management
│   │   └── Notifications/    # Real-time notifications (SignalR)
│   ├── Shared/
│   │   ├── Shared.Contracts/ # DTOs, Events, Proto files
│   │   └── Shared.Infrastructure/ # RabbitMQ, common utilities
│   └── Frontend/
│       └── marketplace-ui/   # Angular application
├── deploy/
│   ├── docker/               # Dockerfiles
│   └── k8s/                  # Kubernetes manifests
└── docker-compose.yml        # Local development setup
```

## Services

### Identity API (Port 5001)
- User registration and login
- JWT token generation and refresh
- Password management
- Publishes user events to RabbitMQ

### Users API (Port 5002)
- User profile management
- Location tracking
- Provider search by location
- **gRPC service** for inter-service calls
- Rating system

### Orders API (Port 5003)
- Order creation and management
- Status workflow (Pending → Accepted → InProgress → Completed)
- Bid system for providers
- Publishes order events to RabbitMQ
- Calls Users service via **gRPC**

### Notifications API (Port 5004)
- **SignalR Hub** for real-time updates
- Consumes RabbitMQ events
- Stores notification history
- Broadcasts to connected clients:
  - Order status updates
  - New orders nearby (for providers)
  - Provider location updates

### API Gateway (Port 5000)
- Single entry point
- Request routing via YARP
- JWT validation
- CORS handling

## Getting Started

### Prerequisites
- .NET 8 SDK
- Node.js 18+
- Docker Desktop
- SQL Server (or use Docker)

### Run with Docker Compose

```bash
# From root directory
docker-compose up -d
```

Services will be available at:
- Frontend: http://localhost
- API Gateway: http://localhost:5000
- RabbitMQ Management: http://localhost:15672

### Run Locally

1. **Start Infrastructure**
```bash
# SQL Server
docker run -e "ACCEPT_EULA=Y" -e "SA_PASSWORD=YourStrong@Password123" -p 1433:1433 -d mcr.microsoft.com/mssql/server:2022-latest

# RabbitMQ
docker run -d -p 5672:5672 -p 15672:15672 rabbitmq:3-management
```

2. **Run Services**
```bash
# In separate terminals
cd src/Services/Identity/Identity.API && dotnet run
cd src/Services/Users/Users.API && dotnet run
cd src/Services/Orders/Orders.API && dotnet run
cd src/Services/Notifications/Notifications.API && dotnet run
cd src/Services/ApiGateway/ApiGateway.API && dotnet run
```

3. **Run Frontend**
```bash
cd src/Frontend/marketplace-ui
npm install
npm start
```

## Kubernetes Deployment

```bash
# Create namespace and configs
kubectl apply -f deploy/k8s/00-namespace-config.yaml

# Deploy infrastructure
kubectl apply -f deploy/k8s/01-sqlserver.yaml
kubectl apply -f deploy/k8s/02-rabbitmq.yaml

# Wait for healthy status, then deploy services
kubectl apply -f deploy/k8s/03-identity-api.yaml
kubectl apply -f deploy/k8s/04-microservices.yaml
kubectl apply -f deploy/k8s/05-gateway-frontend.yaml
```

## API Endpoints

### Authentication
- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login
- `POST /api/auth/refresh` - Refresh token
- `GET /api/auth/me` - Get current user

### Users
- `GET /api/users` - List users
- `GET /api/users/{id}` - Get user
- `PUT /api/users/{id}` - Update user
- `GET /api/users/providers/nearby` - Find nearby providers

### Orders
- `GET /api/orders` - List orders
- `GET /api/orders/my-orders` - Get user's orders
- `POST /api/orders` - Create order
- `PUT /api/orders/{id}/status` - Update status
- `POST /api/orders/{id}/accept` - Accept order (provider)

### Notifications
- `GET /api/notifications` - Get notifications
- `PUT /api/notifications/{id}/read` - Mark as read
- `PUT /api/notifications/read-all` - Mark all as read

### SignalR Hub
Connect to `/hubs/notifications` with JWT token:
- `ReceiveNotification` - Receive new notification
- `OrderStatusUpdate` - Order status changed
- `ProviderLocationUpdate` - Real-time location
- `NewOrderNearby` - New order in provider's area

## Event Flow (RabbitMQ)

```
[Order Created] → orders.exchange → notifications.order.events.queue
                                            ↓
                              [Notification Service] → SignalR → Client
```

Events:
- `order.created` - New order published
- `order.accepted` - Provider accepted
- `order.status.changed` - Status transition
- `order.completed` - Job finished
- `user.created` - New user registered
- `user.location.updated` - Location change

## License

MIT
