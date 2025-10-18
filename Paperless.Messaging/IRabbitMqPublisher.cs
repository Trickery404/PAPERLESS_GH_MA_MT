namespace Paperless.Messaging;

public interface IRabbitMqPublisher
{
    Task PublishDocumentForProcessingAsync(object payload);
}
