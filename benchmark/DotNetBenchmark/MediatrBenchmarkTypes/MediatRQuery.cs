using MediatR;

namespace DotNetBenchmarks.MediatrBenchmarkTypes;

public sealed record MediatRQuery : IRequest<string>;
