namespace Josephan.CQRS.UnitTests.Support;

public sealed record OrderPlaced : INotification;

public sealed record SingleHandlerEvent : INotification;

public sealed record UnhandledEvent : INotification;

public sealed record FailingEvent : INotification;

public sealed record SingleFailingEvent : INotification;

public sealed record RendezvousEvent : INotification;

public abstract class RecordingHandler<TNotification>(Recorder recorder) : INotificationHandler<TNotification>
    where TNotification : INotification
{
    public async Task Handle(TNotification notification, CancellationToken cancellationToken)
    {
        recorder.Token = cancellationToken;
        recorder.Add("start");
        await Task.Yield();
        recorder.Add("end");
    }
}

public sealed class OrderPlacedEmail(Recorder recorder) : RecordingHandler<OrderPlaced>(recorder);

public sealed class OrderPlacedAudit(Recorder recorder) : RecordingHandler<OrderPlaced>(recorder);

public sealed class SingleEventHandler(Recorder recorder) : RecordingHandler<SingleHandlerEvent>(recorder);

public sealed class FirstFailingHandler : INotificationHandler<FailingEvent>
{
    public Task Handle(FailingEvent notification, CancellationToken cancellationToken)
        => throw new InvalidOperationException("first");
}

public sealed class SucceedingHandler(Recorder recorder) : RecordingHandler<FailingEvent>(recorder);

public sealed class SecondFailingHandler : INotificationHandler<FailingEvent>
{
    public Task Handle(FailingEvent notification, CancellationToken cancellationToken)
        => throw new ArgumentException("second");
}

public sealed class OnlyFailingHandler : INotificationHandler<SingleFailingEvent>
{
    public Task Handle(SingleFailingEvent notification, CancellationToken cancellationToken)
        => throw new InvalidOperationException("only");
}

/// <summary>Lets two handlers finish only when both are running at the same time.</summary>
public sealed class Rendezvous
{
    private readonly TaskCompletionSource _both = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _arrived;

    public Task Arrive()
    {
        if (Interlocked.Increment(ref _arrived) == 2)
        {
            _both.SetResult();
        }

        return _both.Task.WaitAsync(TimeSpan.FromSeconds(5));
    }
}

public sealed class LeftHandler(Rendezvous rendezvous) : INotificationHandler<RendezvousEvent>
{
    public Task Handle(RendezvousEvent notification, CancellationToken cancellationToken) => rendezvous.Arrive();
}

public sealed class RightHandler(Rendezvous rendezvous) : INotificationHandler<RendezvousEvent>
{
    public Task Handle(RendezvousEvent notification, CancellationToken cancellationToken) => rendezvous.Arrive();
}
