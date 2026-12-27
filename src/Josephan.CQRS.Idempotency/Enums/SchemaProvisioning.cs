namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Controls whether a database store creates its schema and table on its own.
/// </summary>
public enum SchemaProvisioning
{
    /// <summary>
    /// The store creates the schema and the table when they do not exist. This is the default.
    /// </summary>
    Auto,

    /// <summary>
    /// The store never changes the database. Create the table yourself, for example in your own migration,
    /// using the script exposed by the store's package.
    /// </summary>
    None
}
