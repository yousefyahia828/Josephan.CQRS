# Josephan.CQRS.Idempotency.AspNetCore

> ASP.NET Core exception handler that turns [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency) errors into problem details.

```bash
dotnet add package Josephan.CQRS.Idempotency.AspNetCore --prerelease
```

## Setup

```csharp
builder.Services.AddIdempotencyExceptionHandler();                    // first: specific
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();       // then: your catch-all
builder.Services.AddProblemDetails();

app.UseExceptionHandler();
```

**Order matters.** Handlers run in registration order, and the first one that handles an exception stops the chain.

| Exception | Status |
|---|---|
| `IdempotencyInProgressException` | 409 Conflict |
| `IdempotencyClaimLostException` | 409 Conflict |
| `IdempotencyKeyMismatchException` | 422 Unprocessable Entity |
| Anything else | Left to the next handler |

The package does not read the key from the request. Put it on your command yourself:

```csharp
app.MapPost("/orders", async (
    CreateOrderRequest body,
    [FromHeader(Name = "Idempotency-Key")] Guid key,
    ISender sender) =>
        Results.Ok(await sender.Send(new CreateOrderCommand(key, body.Product))));
```

## Related packages

- [`Josephan.CQRS.Idempotency`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency)
- [`Josephan.CQRS.Idempotency.PostgreSql`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.PostgreSql)
- [`Josephan.CQRS.Idempotency.SqlServer`](https://www.nuget.org/packages/Josephan.CQRS.Idempotency.SqlServer)

## License

MIT © [Yousef Yahia](https://github.com/yousefyahia828)
