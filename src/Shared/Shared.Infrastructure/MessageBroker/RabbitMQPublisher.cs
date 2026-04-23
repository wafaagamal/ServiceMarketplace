using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using Shared.Contracts.Events;

namespace Shared.Infrastructure.MessageBroker;

public interface IMessagePublisher
{
    Task PublishAsync<T>(T message, string exchange, string routingKey, CancellationToken cancellationToken = default) where T : IIntegrationEvent;
    bool IsConnected { get; }
}

public class RabbitMQPublisher : IMessagePublisher, IDisposable
{
    private readonly ILogger<RabbitMQPublisher> _logger;
    private readonly RabbitMQSettings _settings;
    private IConnection? _connection;
    private IChannel? _channel;
    private bool _disposed;
    private bool _connectionFailed;
    private DateTime _lastConnectionAttempt = DateTime.MinValue;
    private readonly TimeSpan _reconnectCooldown = TimeSpan.FromSeconds(30);
    private readonly SemaphoreSlim _connectionLock = new(1, 1);
    
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public bool IsConnected => _connection is { IsOpen: true } && _channel is { IsOpen: true };

    public RabbitMQPublisher(IOptions<RabbitMQSettings> settings, ILogger<RabbitMQPublisher> logger)
    {
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task PublishAsync<T>(T message, string exchange, string routingKey, CancellationToken cancellationToken = default) 
        where T : IIntegrationEvent
    {
        try
        {
            await EnsureConnectionAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to connect to RabbitMQ. Message {EventType} will not be published.", message.EventType);
            return; // Graceful degradation - don't crash the app
        }
        
        if (_channel == null || !_channel.IsOpen)
        {
            _logger.LogWarning("RabbitMQ channel is not available. Message {EventType} will not be published. Check RabbitMQ connection.", message.EventType);
            return; // Graceful degradation
        }

        try
        {
            var json = JsonSerializer.Serialize(message, JsonOptions);
            var body = Encoding.UTF8.GetBytes(json);

            var properties = new BasicProperties
            {
                DeliveryMode = DeliveryModes.Persistent,
                ContentType = "application/json",
                MessageId = message.EventId.ToString(),
                Timestamp = new AmqpTimestamp(DateTimeOffset.UtcNow.ToUnixTimeSeconds()),
                Type = message.EventType
            };

            await _channel.BasicPublishAsync(
                exchange: exchange,
                routingKey: routingKey,
                mandatory: false,
                basicProperties: properties,
                body: body,
                cancellationToken: cancellationToken);

            _logger.LogInformation(
                "Published message {EventType} with ID {EventId} to exchange {Exchange} with routing key {RoutingKey}",
                message.EventType, message.EventId, exchange, routingKey);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error publishing message {EventType} to exchange {Exchange}. Message will be lost.", 
                message.EventType, exchange);
            // Reset connection state so we retry on next publish
            await ResetConnectionAsync();
        }
    }

    private async Task EnsureConnectionAsync(CancellationToken cancellationToken)
    {
        if (IsConnected)
        {
            return;
        }

        // Check cooldown to avoid spamming connection attempts
        if (_connectionFailed && DateTime.UtcNow - _lastConnectionAttempt < _reconnectCooldown)
        {
            return;
        }

        await _connectionLock.WaitAsync(cancellationToken);
        try
        {
            // Double-check after acquiring lock
            if (IsConnected)
            {
                return;
            }

            _lastConnectionAttempt = DateTime.UtcNow;

            var factory = new ConnectionFactory
            {
                HostName = _settings.HostName,
                Port = _settings.Port,
                UserName = _settings.UserName,
                Password = _settings.Password,
                VirtualHost = _settings.VirtualHost
            };

            for (int i = 0; i < _settings.RetryCount; i++)
            {
                try
                {
                    _connection = await factory.CreateConnectionAsync(cancellationToken);
                    _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);
                    
                    // Declare exchanges
                    await _channel.ExchangeDeclareAsync(RabbitMQExchanges.Orders, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
                    await _channel.ExchangeDeclareAsync(RabbitMQExchanges.Users, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
                    await _channel.ExchangeDeclareAsync(RabbitMQExchanges.Notifications, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
                    
                    _connectionFailed = false;
                    _logger.LogInformation("Successfully connected to RabbitMQ at {Host}:{Port}", 
                        _settings.HostName, _settings.Port);
                    return;
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to connect to RabbitMQ, attempt {Attempt}/{MaxAttempts}", 
                        i + 1, _settings.RetryCount);
                    
                    if (i < _settings.RetryCount - 1)
                    {
                        await Task.Delay(_settings.RetryDelayMs, cancellationToken);
                    }
                }
            }

            _connectionFailed = true;
            _logger.LogError("Could not connect to RabbitMQ at {Host}:{Port} after {RetryCount} attempts. Messages will not be published until connection is restored.", 
                _settings.HostName, _settings.Port, _settings.RetryCount);
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    private async Task ResetConnectionAsync()
    {
        await _connectionLock.WaitAsync();
        try
        {
            _channel?.Dispose();
            _connection?.Dispose();
            _channel = null;
            _connection = null;
            _connectionFailed = false; // Allow retry on next publish
        }
        finally
        {
            _connectionLock.Release();
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        
        _channel?.Dispose();
        _connection?.Dispose();
        _connectionLock.Dispose();
        _disposed = true;
    }
}
