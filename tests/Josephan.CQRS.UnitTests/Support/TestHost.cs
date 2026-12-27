using Microsoft.Extensions.DependencyInjection;

namespace Josephan.CQRS.UnitTests.Support;

internal sealed class TestHost : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    public TestHost(Action<CqrsBuilder>? configure = null, Action<IServiceCollection>? configureServices = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<Recorder>();
        configureServices?.Invoke(services);
        services.AddCQRS(cqrs =>
        {
            cqrs.AddHandlersFromAssemblies(typeof(TestHost).Assembly);
            configure?.Invoke(cqrs);
        });

        _provider = services.BuildServiceProvider(validateScopes: true);
        _scope = _provider.CreateScope();
    }

    public IServiceProvider Services => _scope.ServiceProvider;
    public ISender Sender => Services.GetRequiredService<ISender>();
    public INotificationPublisher Publisher => Services.GetRequiredService<INotificationPublisher>();
    public Recorder Recorder => Services.GetRequiredService<Recorder>();

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }
}
