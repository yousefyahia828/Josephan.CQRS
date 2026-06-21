using Josephan.CQRS;

namespace DotNetBenchmarks.CqrsBenchmarkTypes;

public sealed record CqrsQuery : IQuery<Unit>;