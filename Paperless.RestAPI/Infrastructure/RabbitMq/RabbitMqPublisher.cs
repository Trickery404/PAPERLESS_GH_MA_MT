using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
namespace Paperless.RestAPI.Infrastructure.RabbitMq
{

    using System.Text;
    using System.Text.Json;
    using Microsoft.Extensions.Logging;
    using Microsoft.Extensions.Options;
    using RabbitMQ.Client;

    public class RabbitMqOptions
    {
        public string Host { get; set; } = "rabbitmq";
        public string Username { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public string Exchange { get; set; } = "paperless.exchange";
        public string Queue { get; set; } = "documents.to_ocr";
        public string RoutingKey { get; set; } = "documents.ocr";
    }



    public class RabbitMqPublisher : IRabbitMqPublisher, IAsyncDisposable
    {
        private readonly RabbitMqOptions _opts;
        private readonly ILogger<RabbitMqPublisher> _logger;
        private readonly IConfiguration _config;
        private IConnection? _connection;
        private IChannel? _channel;

        public RabbitMqPublisher(IOptions<RabbitMqOptions> opts, ILogger<RabbitMqPublisher> logger)
        {
            _opts = opts.Value;
            _logger = logger;
        }

        public async Task InitializeAsync()
        {
            var factory = new ConnectionFactory
            {
                HostName = _opts.Host,
                UserName = _opts.Username,
                Password = _opts.Password
            };

            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();

            await _channel.ExchangeDeclareAsync(_opts.Exchange, ExchangeType.Direct, durable: true, autoDelete: false);
            await _channel.QueueDeclareAsync(_opts.Queue, durable: true, exclusive: false, autoDelete: false);
            await _channel.QueueBindAsync(_opts.Queue, _opts.Exchange, _opts.RoutingKey);

            _logger.LogInformation("RabbitMQ Publisher initialized");
        }

        public async Task PublishDocumentForProcessingAsync(object payload)
        {
            if (_channel == null)
            {
                throw new InvalidOperationException("RabbitMQ channel not initialized. Call InitializeAsync() first.");
            }

            var json = JsonSerializer.Serialize(payload);
            var body = Encoding.UTF8.GetBytes(json);

            var props = new BasicProperties { DeliveryMode = DeliveryModes.Persistent };

            await _channel.BasicPublishAsync(
                exchange: _opts.Exchange,
                routingKey: _opts.RoutingKey,
                mandatory: false,
                basicProperties: props,
                body: body
            );

            _logger.LogInformation("Message published to {Exchange} with routing key {RoutingKey}", _opts.Exchange, _opts.RoutingKey);
        }

        public async ValueTask DisposeAsync()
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

            _logger.LogInformation("RabbitMQ connection closed");
        }
    }




}
