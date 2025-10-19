namespace Paperless.Messaging;

// Defines the contract for a message publisher.
public interface IRabbitMqPublisher
{
    // Publishes a message to a queue for asynchronous document processing (e.g., OCR).
    Task PublishDocumentForProcessingAsync(object payload);
}
