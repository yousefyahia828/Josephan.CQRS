using System.Diagnostics;

namespace Josephan.CQRS.Idempotency.SqlServer;

/// <summary>
/// The SQL the store needs, for applications that create the table themselves.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class SqlServerIdempotencyScripts
{
    /// <summary>
    /// A script that creates the schema, table and index when they are missing.
    /// </summary>
    /// <param name="schema">The schema name.</param>
    /// <param name="tableName">The table name.</param>
    /// <returns>A single batch that can run more than once.</returns>
    public static string GetCreateTableScript(
        string schema = SqlServerIdempotencyOptions.DefaultSchema,
        string tableName = SqlServerIdempotencyOptions.DefaultTableName)
    {
        SqlServerIdentifier.Validate(schema, nameof(schema));
        SqlServerIdentifier.Validate(tableName, nameof(tableName), SqlServerIdentifier.MaxTableNameLength);

        var table = $"{SqlServerIdentifier.Quote(schema)}.{SqlServerIdentifier.Quote(tableName)}";

        // The binary collation keeps command types that differ only in case apart.
        // 400 characters and the GUID stay under the 900 byte limit of a clustered key.
        return $"""
            IF SCHEMA_ID(N'{schema}') IS NULL EXEC(N'CREATE SCHEMA [{schema}]');

            IF OBJECT_ID(N'{table}', N'U') IS NULL
            BEGIN
                CREATE TABLE {table} (
                    CommandType nvarchar(400) COLLATE Latin1_General_BIN2 NOT NULL,
                    CommandId uniqueidentifier NOT NULL,
                    Fingerprint nvarchar(256) NOT NULL,
                    Status smallint NOT NULL,
                    ClaimToken uniqueidentifier NOT NULL,
                    Response varbinary(max) NULL,
                    ExpiresAt datetimeoffset(7) NOT NULL,
                    CONSTRAINT [PK_{tableName}] PRIMARY KEY (CommandId, CommandType));

                CREATE INDEX [IX_{tableName}_ExpiresAt] ON {table} (ExpiresAt);
            END
            """;
    }
}
