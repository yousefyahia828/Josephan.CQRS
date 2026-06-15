namespace Josephan.CQRS;

/// <summary>
/// Defines a unified sender for dispatching both commands and queries through the pipeline.
/// </summary>
public interface ISender : ICommandSender, IQuerySender;