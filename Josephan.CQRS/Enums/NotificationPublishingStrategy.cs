namespace Josephan.CQRS.Enums;

/// <summary>
/// Specifies the strategy used to publish notifications to registered handlers.
/// </summary>
public enum NotificationPublishingStrategy
{
    /// <summary>
    /// Handlers are executed sequentially (one after another).
    /// Preserves execution order.
    /// </summary>
    Sequential,

    /// <summary>
    /// Handlers are executed in parallel for improved throughput.
    /// Order of execution is not guaranteed.
    /// </summary>
    Parallel
}
