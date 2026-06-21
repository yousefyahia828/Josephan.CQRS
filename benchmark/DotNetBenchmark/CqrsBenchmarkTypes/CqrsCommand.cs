using Josephan.CQRS;

namespace DotNetBenchmarks.CqrsBenchmarkTypes;

public sealed record CqrsCommand : ICommand;
public sealed record CqrsCommandWithResponse : ICommand<Unit>;
