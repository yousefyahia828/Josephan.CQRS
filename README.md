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
public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TRequest, TResponse> next,
        CancellationToken ct)
    {
        Console.WriteLine($"Handling {typeof(TRequest).Name}");
        var response = await next(request, ct);
        Console.WriteLine($"Handled {typeof(TRequest).Name}");
        return response;
    }
}
```

### Register Behaviors

```csharp
// Open-generic (applies to all requests)
services.AddCQRS(typeof(Program).Assembly, cfg =>
{
    cfg.AddBehavior(typeof(ValidationBehavior<,>));
    cfg.AddBehavior(typeof(LoggingBehavior<,>));
});

// Closed-generic (applies to a specific request)
services.AddCQRS(typeof(Program).Assembly, cfg =>
{
    cfg.AddBehavior<GetUserQuery, UserDto, CachingBehavior>();
});
```

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)
