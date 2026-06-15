namespace Josephan.CQRS.Tests.Behaviors;

public static class ExecutionOrder
{
    public static List<string> Events { get; } = [];

    public static void Reset() => Events.Clear();
}

public static class OneSideExecutionOrder
{
    public static List<string> Events { get; } = [];

    public static void Reset() => Events.Clear();
}