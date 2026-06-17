using Josephan.CQRS.Dispatching;
using Josephan.CQRS.Enums;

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
    /// /// <param name="publishingStrategy">
    /// Specifies the execution strategy for handlers:
    /// sequential execution or parallel execution.
    /// Default is <see cref="NotificationPublishingStrategy.Sequential"/>.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the operation.</param>
    /// <returns>A task representing the asynchronous operation.</returns>
    Task PublishAsync(
        INotification notification,
        NotificationPublishingStrategy publishingStrategy = NotificationPublishingStrategy.Sequential,
        CancellationToken cancellationToken = default);
}