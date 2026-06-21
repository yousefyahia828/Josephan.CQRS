using MediatR;

namespace DotNetBenchmarks.MediatrBenchmarkTypes;

public sealed record MediatRCommand : IRequest;

public sealed record MediatRCommandWithResponse : IRequest<Unit>;