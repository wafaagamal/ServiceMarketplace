using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using Shared.Contracts.Events;

namespace Shared.Infrastructure.MessageBroker;

public interface IMessageHandler<in T> where T : IIntegrationEvent
{
    Task HandleAsync(T message, CancellationToken cancellationToken = default);
}

public abstract class RabbitMQConsumerBase : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger _logger;
    private readonly RabbitMQSettings _settings;
    private IConnection? _connection;
    private IChannel? _channel;

    protected abstract string QueueName { get; }
    protected abstract string Exchange { get; }
    protected abstract string RoutingKey { get; }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    protected RabbitMQConsumerBase(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMQSettings> settings,
        ILogger logger)
    {
        _scopeFactory = scopeFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await InitializeAsync(stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize RabbitMQ consumer for queue {Queue}. The consumer will not process messages.", QueueName);
            return; // Exit gracefully without crashing the app
        }

        if (_channel == null)
        {
            _logger.LogError("Failed to initialize RabbitMQ channel");
            return;
        }

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var body = ea.Body.ToArray();
                var message = Encoding.UTF8.GetString(body);
                
                _logger.LogInformation("Received message from queue {Queue}: {MessageType}", 
                    QueueName, ea.BasicProperties?.Type);

                await ProcessMessageAsync(message, stoppingToken);
                
                await _channel.BasicAckAsync(ea.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing message from queue {Queue}", QueueName);
                await _channel.BasicNackAsync(ea.DeliveryTag, false, true, stoppingToken);
            }
        };

        await _channel.BasicConsumeAsync(QueueName, false, consumer, stoppingToken);
        
        _logger.LogInformation("Started consuming from queue {Queue}", QueueName);
        
        // Keep running until cancelled
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(1000, stoppingToken);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown
        }
    }

    protected abstract Task ProcessMessageAsync(string message, CancellationToken cancellationToken);

    protected T? DeserializeMessage<T>(string message) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(message, JsonOptions);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to deserialize message to type {Type}", typeof(T).Name);
            return null;
        }
    }

    protected IServiceScope CreateScope() => _scopeFactory.CreateScope();

    private async Task InitializeAsync(CancellationToken cancellationToken)
    {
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

                await _channel.ExchangeDeclareAsync(Exchange, ExchangeType.Topic, durable: true, cancellationToken: cancellationToken);
                await _channel.QueueDeclareAsync(QueueName, durable: true, exclusive: false, autoDelete: false, cancellationToken: cancellationToken);
                await _channel.QueueBindAsync(QueueName, Exchange, RoutingKey, cancellationToken: cancellationToken);
                
                await _channel.BasicQosAsync(0, 10, false, cancellationToken);

                _logger.LogInformation("Successfully initialized consumer for queue {Queue}", QueueName);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to initialize RabbitMQ consumer, attempt {Attempt}/{MaxAttempts}",
                    i + 1, _settings.RetryCount);

                if (i < _settings.RetryCount - 1)
                {
                    await Task.Delay(_settings.RetryDelayMs, cancellationToken);
                }
            }
        }

        _logger.LogError("Could not initialize RabbitMQ consumer after {RetryCount} attempts", _settings.RetryCount);
    }

    public override void Dispose()
    {
        _channel?.Dispose();
        _connection?.Dispose();
        base.Dispose();
    }
}
