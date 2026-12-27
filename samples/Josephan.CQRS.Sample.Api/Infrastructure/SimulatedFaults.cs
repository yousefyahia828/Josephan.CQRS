namespace Josephan.CQRS.Sample.Api.Infrastructure;

/// <summary>
/// Set per request from the query string. Kept outside the command so it does not change the payload hash.
/// </summary>
public sealed class SimulatedFaults
{
    public TimeSpan Delay { get; set; }
    public bool Fail { get; set; }
}
