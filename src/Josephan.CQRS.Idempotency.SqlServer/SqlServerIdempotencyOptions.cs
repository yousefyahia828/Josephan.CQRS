namespace Josephan.CQRS.Idempotency.SqlServer;

/// <summary>
/// Options of the SQL Server idempotency store.
/// </summary>
public sealed class SqlServerIdempotencyOptions
{
    /// <summary>The default schema.</summary>
    public const string DefaultSchema = "cqrs";

    /// <summary>The default table name.</summary>
    public const string DefaultTableName = "IdempotencyKeys";

    /// <summary>The schema of the table.</summary>
    public string Schema { get; set; } = DefaultSchema;

    /// <summary>The table name.</summary>
    public string TableName { get; set; } = DefaultTableName;

    /// <summary>Whether the store creates the schema and table itself.</summary>
    public SchemaProvisioning SchemaProvisioning { get; set; } = SchemaProvisioning.Auto;

    /// <summary>How many expired keys one cleanup statement deletes.</summary>
    public int CleanupBatchSize { get; set; } = 1000;

    internal void Validate()
    {
        SqlServerIdentifier.Validate(Schema, nameof(Schema));
        SqlServerIdentifier.Validate(TableName, nameof(TableName), SqlServerIdentifier.MaxTableNameLength);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(CleanupBatchSize, 0, nameof(CleanupBatchSize));

        if (!Enum.IsDefined(SchemaProvisioning))
        {
            throw new ArgumentOutOfRangeException(nameof(SchemaProvisioning));
        }
    }
}
