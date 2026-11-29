using System.Text;
using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using SupportChat.Domain.Entities;
using SupportChat.Domain.Events;
using SupportChat.Domain.Persistence;

namespace SupportChat.HistoryWorker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly IConfiguration _configuration;
    private readonly IServiceScopeFactory _scopeFactory;

    public Worker(
        ILogger<Worker> logger,
        IConfiguration configuration,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _configuration = configuration;
        _scopeFactory = scopeFactory;
    }

    protected override Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _configuration["RabbitMQ:Host"] ?? "localhost",
            Port = int.Parse(_configuration["RabbitMQ:Port"] ?? "5672"),
            UserName = _configuration["RabbitMQ:Username"] ?? "guest",
            Password = _configuration["RabbitMQ:Password"] ?? "guest"
        };

        var connection = factory.CreateConnection();
        var channel = connection.CreateModel();

        channel.ExchangeDeclare("support-chat", ExchangeType.Topic, durable: true);
        channel.QueueDeclare("support-chat.message-history", durable: true, exclusive: false, autoDelete: false);
        channel.QueueBind("support-chat.message-history", "support-chat", "chat.message.received");

        var consumer = new EventingBasicConsumer(channel);
        consumer.Received += async (_, delivery) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(delivery.Body.ToArray());
                var messageEvent = JsonSerializer.Deserialize<ChatMessageReceivedEvent>(json);

                if (messageEvent is null)
                {
                    channel.BasicNack(delivery.DeliveryTag, false, true);
                    return;
                }

                using var scope = _scopeFactory.CreateScope();
                var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();

                dbContext.Messages.Add(new Message
                {
                    Id = messageEvent.MessageId,
                    ConversationId = messageEvent.ConversationId,
                    SenderId = messageEvent.SenderId,
                    SenderRole = messageEvent.SenderRole,
                    Content = messageEvent.Content,
                    SentAt = messageEvent.SentAt
                });

                await dbContext.SaveChangesAsync(stoppingToken);
                channel.BasicAck(delivery.DeliveryTag, false);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Failed to persist chat message");
                channel.BasicNack(delivery.DeliveryTag, false, true);
            }
        };

        channel.BasicConsume("support-chat.message-history", autoAck: false, consumer);

        stoppingToken.Register(() =>
        {
            channel.Dispose();
            connection.Dispose();
        });

        _logger.LogInformation("History worker is listening for chat message events");
        return Task.CompletedTask;
    }
}
