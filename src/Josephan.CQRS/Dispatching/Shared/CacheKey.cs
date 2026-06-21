namespace Josephan.CQRS.Dispatching.Shared;

internal readonly record struct CacheKey(
    Type RequestType,
    Type ResponseType);