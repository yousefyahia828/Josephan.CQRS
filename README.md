# Josephan.CQRS

A lightweight, high-performance CQRS library for .NET with a clean pipeline behavior system.

## Installation

```bash
dotnet add package Josephan.CQRS
```

## Getting Started

### Register Services

```csharp
services.AddCQRS(typeof(Program).Assembly, cfg =>
{
    cfg.AddBehavior(typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(LoggingBehavior<,>));
});
```

## Commands

### Define a Command

```csharp
public record CreateUserCommand(string Name, string Email) : ICommand;
```

### Handle a Command

```csharp
public class CreateUserCommandHandler : ICommandHandler<CreateUserCommand>
{
    public Task Handle(CreateUserCommand command, CancellationToken ct = default)
    {
        // handle logic
        return Task.CompletedTask;
    }
}
```

### Command with Response

```csharp
public record CreateUserCommand(string Name) : ICommand<Guid>;

public class CreateUserCommandHandler : ICommandHandler<CreateUserCommand, Guid>
{
    public Task<Guid> Handle(CreateUserCommand command, CancellationToken ct = default)
    {
        return Task.FromResult(Guid.NewGuid());
    }
}
```

### Send a Command

```csharp
public class UserService(ISender sender)
{
    public Task CreateUser(string name, string email)
        => sender.Send(new CreateUserCommand(name, email));
}
```

## Queries

### Define a Query

```csharp
public record GetUserQuery(Guid Id) : IQuery<UserDto>;
```

### Handle a Query

```csharp
public class GetUserQueryHandler : IQueryHandler<GetUserQuery, UserDto>
{
    public Task<UserDto> Handle(GetUserQuery query, CancellationToken ct = default)
    {
        // handle logic
        return Task.FromResult(new UserDto(query.Id, "Yousef"));
    }
}
```

### Send a Query

```csharp
var user = await sender.Send(new GetUserQuery(id));
```

## Notifications

### Define a Notification

```csharp
public record UserCreatedEvent(Guid UserId) : INotification;
```

### Handle a Notification

```csharp
public class SendWelcomeEmailHandler : INotificationHandler<UserCreatedEvent>
{
    public Task Handle(UserCreatedEvent notification, CancellationToken ct = default)
    {
        // send email
        return Task.CompletedTask;
    }
}
```

### Publish a Notification

```csharp
public class UserService(ISender sender, INotificationPublisher publisher)
{
    public async Task CreateUser(string name, string email)
    {
        await sender.Send(new CreateUserCommand(name, email));
        await publisher.PublishAsync(new UserCreatedEvent(Guid.NewGuid()));
    }
}
```

## Pipeline Behaviors

### Define a Behavior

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

### Register Behaviors

```csharp
// Open-generic — applies to all requests
services.AddCQRS(typeof(Program).Assembly, cfg =>
{
    cfg.AddBehavior(typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(LoggingBehavior<,>));
});

// Closed-generic — applies to a specific request/response pair
services.AddCQRS(typeof(Program).Assembly, cfg =>
{
    cfg.AddBehavior<GetUserQuery, UserDto, CachingBehavior>();
});
```

### Command-Only Behaviors

Use `ICommandPipelineBehavior<,>` to apply a behavior exclusively to commands:

```csharp
public class AuditBehavior<TReq, TRes> : ICommandPipelineBehavior<TReq, TRes>
    where TReq : IRequest<TRes>
{
    public async Task<TRes> Handle(
        TReq command,
        RequestHandlerDelegate<TReq, TRes> next,
        CancellationToken ct)
    {
        // audit logic
        return await next(command, ct);
    }
}
```

```csharp
services.AddCQRS(typeof(Program).Assembly, cfg =>
{
    cfg.AddCommandBehavior(typeof(AuditBehavior<,>));
});
```

> A behavior cannot implement both `ICommandPipelineBehavior<,>` and `IQueryPipelineBehavior<,>` at the same time.

### Query-Only Behaviors

Use `IQueryPipelineBehavior<,>` to apply a behavior exclusively to queries:

```csharp
public class CachingBehavior<TReq, TRes> : IQueryPipelineBehavior<TReq, TRes>
    where TReq : IQuery<TRes>
{
    public async Task<TRes> Handle(
        TReq query,
        RequestHandlerDelegate<TReq, TRes> next,
        CancellationToken ct)
    {
        // caching logic
        return await next(query, ct);
    }
}
```

```csharp
services.AddCQRS(typeof(Program).Assembly, cfg =>
{
    cfg.AddQueryBehavior(typeof(CachingBehavior<,>));
});
```

> Registering a behavior with the wrong method will throw an `InvalidPipelineBehaviorException` at startup.

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)