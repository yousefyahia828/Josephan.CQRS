# Josephan.CQRS

A lightweight, high-performance CQRS library for .NET with a flexible pipeline behavior system supporting open-generic and closed-generic behaviors.

---

## Installation

```bash
dotnet add package Josephan.CQRS
```

---

## Core Concept

The pipeline is built on:

```csharp
IPipelineBehavior<TRequest, TResponse>
```

and supports:

- Open-generic behaviors (apply to all requests)
- Closed-generic behaviors (apply to specific request/response types)
- Command-only behaviors
- Query-only behaviors

---

## Getting Started

### Register CQRS

```csharp
services.AddCQRS(typeof(Program).Assembly, cfg =>
{
    cfg.AddBehavior(typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(LoggingBehavior<,>));
});
```

---

## Commands

### Define a Command

```csharp
public record CreateUserCommand(string Name, string Email) : ICommand;
```

### Command Handler

```csharp
public class CreateUserCommandHandler : ICommandHandler<CreateUserCommand>
{
    public Task Handle(CreateUserCommand command, CancellationToken ct = default)
        => Task.CompletedTask;
}
```

### Command with Response

```csharp
public record CreateUserCommand(string Name) : ICommand<Guid>;

public class CreateUserCommandHandler : ICommandHandler<CreateUserCommand, Guid>
{
    public Task<Guid> Handle(CreateUserCommand command, CancellationToken ct = default)
        => Task.FromResult(Guid.NewGuid());
}
```

---

## Queries

### Define a Query

```csharp
public record GetUserQuery(Guid Id) : IQuery<UserDto>;
```

### Query Handler

```csharp
public class GetUserQueryHandler : IQueryHandler<GetUserQuery, UserDto>
{
    public Task<UserDto> Handle(GetUserQuery query, CancellationToken ct = default)
        => Task.FromResult(new UserDto(query.Id, "Yousef"));
}
```

---

## Senders

### Using ISender (Unified API)

```csharp
app.MapPost("/users", async (ISender sender) =>
{
    var result = await sender.Send(new CreateUserCommand("Ali", "ali@mail.com"));
    return Results.Ok(result);
});
```

```csharp
app.MapGet("/users/{id}", async (ISender sender, Guid id) =>
{
    var result = await sender.Send(new GetUserQuery(id));
    return Results.Ok(result);
});
```

---

### Command Sender (Command-only API)

```csharp
public class UserService(ICommandSender sender)
{
    public Task<Guid> CreateUser(string name, string email)
        => sender.Send(new CreateUserCommand(name, email));
}
```

---

### Query Sender (Query-only API)

```csharp
public class UserQueryService(IQuerySender sender)
{
    public Task<UserDto> GetUser(Guid id)
        => sender.Send(new GetUserQuery(id));
}
```

---

### When to use what?

- `ISender` → unified CQRS entry point (recommended for most apps)
- `ICommandSender` → command-only services / write side isolation
- `IQuerySender` → query-only services / read side optimization

---

## Pipeline Behaviors

### Open-Generic Behavior

```csharp
public class LoggingBehavior<TReq, TRes> : IPipelineBehavior<TReq, TRes>
    where TReq : IRequest<TRes>
{
    public async Task<TRes> Handle(
        TReq request,
        RequestHandlerDelegate<TReq, TRes> next,
        CancellationToken ct)
    {
        Console.WriteLine($"Handling {typeof(TReq).Name}");
        var response = await next(request, ct);
        Console.WriteLine($"Handled {typeof(TReq).Name}");
        return response;
    }
}
```

---

### Closed-Generic Behavior

```csharp
public class CachingBehavior : IPipelineBehavior<GetUserQuery, UserDto>
{
    public async Task<UserDto> Handle(
        GetUserQuery request,
        RequestHandlerDelegate<GetUserQuery, UserDto> next,
        CancellationToken ct)
    {
        return await next(request, ct);
    }
}
```

---

## Register Behaviors

### Open-generic (global behaviors)

```csharp
cfg.AddBehavior(typeof(LoggingBehavior<,>));
cfg.AddBehavior(typeof(ValidationBehavior<,>));
```

### Closed-generic (specific behavior)

```csharp
cfg.AddBehavior<GetUserQuery, UserDto, CachingBehavior>();
```

---

## Command-Only Behaviors

```csharp
public class AuditBehavior<TReq, TRes> : ICommandPipelineBehavior<TReq, TRes>
    where TReq : IRequest<TRes>
{
    public async Task<TRes> Handle(
        TReq command,
        RequestHandlerDelegate<TReq, TRes> next,
        CancellationToken ct)
        => await next(command, ct);
}
```

```csharp
cfg.AddCommandBehavior(typeof(AuditBehavior<,>));
```

---

## Query-Only Behaviors

```csharp
public class QueryCachingBehavior<TReq, TRes> : IQueryPipelineBehavior<TReq, TRes>
    where TReq : IQuery<TRes>
{
    public async Task<TRes> Handle(
        TReq query,
        RequestHandlerDelegate<TReq, TRes> next,
        CancellationToken ct)
        => await next(query, ct);
}
```

```csharp
cfg.AddQueryBehavior(typeof(QueryCachingBehavior<,>));
```

---

## Benchmark

| Method       | Mean      | Error     | StdDev    | Gen0   | Allocated |
|--------------|----------:|----------:|----------:|-------:|----------:|
| RunJooCQRS   | 1.096 µs  | 0.0159 µs | 0.0149 µs | 0.0973 | 463 B     |
| RunMediatR   | 1.242 µs  | 0.0239 µs | 0.0626 µs | 0.1717 | 816 B     |

### Notes

- `Josephan.CQRS` shows lower mean execution time in this scenario.
- It also allocates significantly less memory per operation.
- The improvement comes mainly from:
  - reduced pipeline overhead
  - cached delegate execution strategy
  - simplified behavior resolution path

### Summary

`Josephan.CQRS` demonstrates a more lightweight pipeline execution model compared to MediatR-style pipelines, with better allocation characteristics and improved throughput in this benchmark scenario.

---

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)