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
    options.UseNpgsql(builder.Configuration.GetConnectionString("Database"))
           .UseSnakeCaseNamingConvention());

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

if (app.Environment.IsDevelopment() || app.Configuration.GetValue<bool>("ApplyMigrations"))
{
    await using var scope = app.Services.CreateAsyncScope();

    await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
}

app.UseHttpsRedirection();

app.MapCarter();

app.Run();