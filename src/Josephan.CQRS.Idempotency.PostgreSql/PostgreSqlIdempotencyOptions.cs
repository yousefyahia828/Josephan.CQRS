namespace Josephan.CQRS.Idempotency.PostgreSql;

/// <summary>
/// Options of the PostgreSQL idempotency store.
/// </summary>
public sealed class PostgreSqlIdempotencyOptions
{
    /// <summary>
    /// The default schema, shared by all Josephan.CQRS packages that use a database.
    /// </summary>
    public const string DefaultSchema = "cqrs";

    /// <summary>
    /// The default table name.
    /// </summary>
    public const string DefaultTableName = "idempotency_keys";

    /// <summary>
    /// The schema that holds the table. Defaults to <c>cqrs</c>. Only letters, digits and underscores are allowed,
    /// and the name is case-sensitive because it is quoted.
    /// </summary>
    public string Schema { get; set; } = DefaultSchema;

    /// <summary>
    /// The table name. Defaults to <c>idempotency_keys</c>. Only letters, digits and underscores are allowed,
    /// up to 48 characters.
    /// </summary>
    public string TableName { get; set; } = DefaultTableName;

    /// <summary>
    /// Whether the store creates the schema and table itself. Defaults to <see cref="SchemaProvisioning.Auto"/>.
    /// With <see cref="SchemaProvisioning.None"/>, create the table yourself using
    /// <see cref="PostgreSqlIdempotencyScripts.GetCreateTableScript"/>.
    /// </summary>
    public SchemaProvisioning SchemaProvisioning { get; set; } = SchemaProvisioning.Auto;

    /// <summary>
    /// How many expired keys are deleted per statement during cleanup, so that cleanup never locks the table
    /// for long. Defaults to 1000.
    /// </summary>
    public int CleanupBatchSize { get; set; } = 1000;

    internal void Validate()
    {
        PostgreSqlIdentifier.Validate(Schema, nameof(Schema));
        PostgreSqlIdentifier.Validate(TableName, nameof(TableName), PostgreSqlIdentifier.MaxTableNameLength);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(CleanupBatchSize, 0, nameof(CleanupBatchSize));

        if (!Enum.IsDefined(SchemaProvisioning))
        {
            throw new ArgumentOutOfRangeException(nameof(SchemaProvisioning));
        }
    }
}
