namespace Shared.Contracts.Enums;

public enum UserType
{
    Client = 1,
    Provider = 2
}

public enum OrderStatus
{
    Pending = 1,
    Accepted = 2,
    InProgress = 3,
    Completed = 4,
    Cancelled = 5,
    Disputed = 6
}

public enum NotificationType
{
    OrderCreated = 1,
    OrderAccepted = 2,
    OrderStarted = 3,
    OrderCompleted = 4,
    OrderCancelled = 5,
    NewMessage = 6,
    PaymentReceived = 7,
    RatingReceived = 8
}
