namespace Paperless.RestAPI.Infrastructure.RabbitMq
{
    public interface IRabbitMqPublisher
    {
        Task PublishDocumentForProcessingAsync(object payload);
    }
}
