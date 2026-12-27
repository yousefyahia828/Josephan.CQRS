namespace Josephan.CQRS.UnitTests.Support;

public sealed record EchoQuery(string Text) : IQuery<string>;

public sealed record UnhandledQuery : IQuery<string>;

public sealed class EchoQueryHandler(Recorder recorder) : IQueryHandler<EchoQuery, string>
{
    public Task<string> Handle(EchoQuery query, CancellationToken cancellationToken)
    {
        recorder.Token = cancellationToken;
        recorder.Add("Handler");
        return Task.FromResult(query.Text);
    }
}
