using BenchmarkDotNet.Attributes;
using DotNetBenchmarks.CqrsBenchmarkTypes;
using DotNetBenchmarks.MediatrBenchmarkTypes;
using Josephan.CQRS;
using Microsoft.Extensions.DependencyInjection;
using System.Reflection;

namespace DotNetBenchmarks;

[MemoryDiagnoser]
public class Benchmarks
{
    private Josephan.CQRS.ISender _cqrsSender;
    private MediatR.ISender _mediatrSender;


    [GlobalSetup]
    public void SetupBenchmark()
    {
        var services = new ServiceCollection();

        Assembly assembly = Assembly.GetExecutingAssembly();

        services.AddLogging();

        services.AddCQRS(options =>
        {
            options.AddHandlersFromAssemblies(assembly);
            options.AddBehavior(typeof(CqrsProfilingBehavior<,>));
        });

        services.AddMediatR(options =>
        {
            options.RegisterServicesFromAssembly(typeof(MediatRCommand).Assembly);
        });

        services.AddTransient(
            typeof(MediatR.IPipelineBehavior<,>),
            typeof(MediatRProfilingBehavior<,>));

        var provider = services.BuildServiceProvider();

        _cqrsSender = provider.GetRequiredService<Josephan.CQRS.ISender>();
        _mediatrSender = provider.GetRequiredService<MediatR.ISender>();
    }

    [Benchmark]
    public async Task SendMediatRCommand()
    {
        await _mediatrSender.Send(new MediatRCommand());
    }

    [Benchmark]
    public async Task SendMediatRQuery()
    {
        await _mediatrSender.Send(new MediatRQuery());
    }


    [Benchmark]
    public async Task SendCqrsCommand()
    {
        await _cqrsSender.Send(new CqrsCommand());
    }

    [Benchmark]
    public async Task SendCqrsCommandWithResponse()
    {
        await _cqrsSender.Send(new CqrsCommandWithResponse());
    }

    [Benchmark]
    public async Task SendCqrsQuery()
    {
        await _cqrsSender.Send(new CqrsQuery());
    }
}
