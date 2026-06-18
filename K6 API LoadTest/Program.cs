using Carter;
using Josephan.CQRS;
using K6_API_LoadTest.CQRS;
using K6_API_LoadTest.Database;
using K6_API_LoadTest.Jwt;
using K6_API_LoadTest.MediatR;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Reflection;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("Database"));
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

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.SaveToken = true;
        options.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            // Just for this demo ☻
            ValidIssuer = JwtProvider.Issuer,
            ValidAudience = JwtProvider.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtProvider.SecretKey))
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    var scope = app.Services.CreateScope();

    var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    context.Database.Migrate();
}

app.UseHttpsRedirection();

app.MapCarter();

// Order is important
app.UseAuthentication();
app.UseAuthorization();

app.Run();