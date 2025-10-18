using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
namespace Paperless.RestAPI.Infrastructure.RabbitMq
{
    public class RabbitMqConsumer : BackgroundService
    {
        private readonly RabbitMqOptions _opts;
        private readonly ILogger<RabbitMqConsumer> _logger;
        private IConnection? _connection;
        private IChannel? _channel;

        public RabbitMqConsumer(IOptions<RabbitMqOptions> opts, ILogger<RabbitMqConsumer> logger)
        {
            _opts = opts.Value;
            _logger = logger;
        }

        public override async Task StartAsync(CancellationToken cancellationToken)
        {
            var factory = new ConnectionFactory
            {
                HostName = _opts.Host,
                UserName = _opts.Username,
                Password = _opts.Password
            };

            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();

            await _channel.ExchangeDeclareAsync(_opts.Exchange, ExchangeType.Direct, durable: true);
            await _channel.QueueDeclareAsync(_opts.Queue, durable: true, exclusive: false, autoDelete: false);
            await _channel.QueueBindAsync(_opts.Queue, _opts.Exchange, _opts.RoutingKey);

            _logger.LogInformation("RabbitMQ Consumer connected to {Host}", _opts.Host);

            await base.StartAsync(cancellationToken);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_channel == null)
                throw new InvalidOperationException("RabbitMQ channel not initialized");

            var consumer = new AsyncEventingBasicConsumer(_channel);

            consumer.ReceivedAsync += async (sender, ea) =>
            {
                try
                {
                    var body = ea.Body.ToArray();
                    var json = Encoding.UTF8.GetString(body);
                    _logger.LogInformation("Received message: {Message}", json);

                    // Deserialize optional:
                    var doc = JsonSerializer.Deserialize<DocumentMessage>(json);
                    if (doc != null)
                    {
                        _logger.LogInformation("Processing document: {FileName}", doc.FileName);
                        // TODO: OCR-Verarbeitung hier einbauen
                    }

                    await _channel!.BasicAckAsync(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error while processing message");
                    await _channel!.BasicNackAsync(ea.DeliveryTag, multiple: false, requeue: true);
                }
            };

            await _channel.BasicConsumeAsync(_opts.Queue, autoAck: false, consumer);
        }

        public override async Task StopAsync(CancellationToken cancellationToken)
        {
            if (_channel != null)
            {
                await _channel.CloseAsync();
                await _channel.DisposeAsync();
            }

            if (_connection != null)
            {
                await _connection.CloseAsync();
                await _connection.DisposeAsync();
            }

            _logger.LogInformation("RabbitMQ Consumer stopped");
        }
    }

    public class DocumentMessage
    {
        public string FileName { get; set; } = "";
        public string? DocumentId { get; set; }
    }
}
