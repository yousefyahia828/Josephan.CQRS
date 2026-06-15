namespace Josephan.CQRS;

/// <summary>
/// Defines a publisher for dispatching notifications to all registered handlers.
/// </summary>
public interface INotificationPublisher
{
    /// <summary>
    /// Publishes a notification to all registered handlers.
    /// </summary>
    /// <param name="notification">The notification to publish.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task PublishAsync(INotification notification);

    /// <summary>
    /// Publishes a notification to all registered handlers.
    /// </summary>
    /// <param name="notification">The notification to publish.</param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task PublishAsync(INotification notification, CancellationToken cancellationToken);
}