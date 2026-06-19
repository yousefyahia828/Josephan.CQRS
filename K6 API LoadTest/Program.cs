using Carter;
using Josephan.CQRS;
using K6_API_LoadTest.CQRS;
using K6_API_LoadTest.Database;
using K6_API_LoadTest.Jwt;
using K6_API_LoadTest.MediatR;
using Microsoft.EntityFrameworkCore;
using System.Reflection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    // For MS Sql Server
    //options.UseSqlServer(builder.Configuration.GetConnectionString("Database"));

    // For Postgres
    options.UseNpgsql(builder.Configuration.GetConnectionString("Database"))
           .UseSnakeCaseNamingConvention();
});

Assembly assembly = Assembly.GetExecutingAssembly();

builder.Services.AddCQRS(cfg =>
{
    cfg.AddHandlersFromAssemblies(assembly);
    cfg.AddBehavior(typeof(CqrsProfilingBehavior<,>));
});

builder.Services.AddMediatR(options => options.RegisterServicesFromAssembly(assembly));

builder.Services.AddTransient(
    typeof(MediatR.IPipelineBehavior<,>),
    typeof(MediatrProfilingBehavior<,>));

builder.Services.AddCarter();

builder.Services.AddScoped<IJwtProvider, JwtProvider>();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    var scope = app.Services.CreateScope();

    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    var exists = await context.Database.SqlQueryRaw<int>(
        "SELECT 1 FROM pg_database WHERE datname = 'load_test_db'")
        .AnyAsync();

    if (!exists)
    {
        context.Database.ExecuteSqlRaw(
           "CREATE DATABASE load_test_db");
    }

    context.Database.Migrate();
}

app.UseHttpsRedirection();

app.MapCarter();

app.Run();