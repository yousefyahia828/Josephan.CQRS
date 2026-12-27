using Josephan.CQRS;
using Josephan.CQRS.Idempotency;
using Josephan.CQRS.Sample.Api.Data;
using Josephan.CQRS.Sample.Api.Infrastructure;
using Josephan.CQRS.Sample.Api.Orders;
using Josephan.CQRS.UnitOfWork;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Connection string 'Database' is missing.");

// One data source for EF Core and the idempotency store.
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseNpgsql(sp.GetRequiredService<NpgsqlDataSource>()));

builder.Services.AddEntityFrameworkUnitOfWork<AppDbContext>();
builder.Services.AddIdempotency(idempotency =>
    idempotency.UsePostgres(sp => sp.GetRequiredService<NpgsqlDataSource>()));

builder.Services.AddCQRS(cqrs =>
{
    cqrs.AddHandlersFromAssemblies(typeof(Program).Assembly);

    // The order matters: the unit of work wraps idempotency.
    cqrs.AddUnitOfWorkBehavior();
    cqrs.AddIdempotencyBehavior();
});

builder.Services.AddScoped<SimulatedFaults>();
builder.Services.AddProblemDetails();
// Before any global exception handler: the first handler that returns true wins.
builder.Services.AddIdempotencyExceptionHandler();

var app = builder.Build();

// Good enough for a sample. A real application uses migrations.
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
}

app.UseExceptionHandler();
app.MapOrderEndpoints();

await app.RunAsync();
