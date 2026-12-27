using System.Diagnostics;

namespace Josephan.CQRS.Idempotency.PostgreSql;

/// <summary>
/// The SQL that creates the idempotency table, for use in your own migrations when
/// <see cref="SchemaProvisioning.None"/> is selected.
/// </summary>
[DebuggerStepThrough]
[DebuggerNonUserCode]
public static class PostgreSqlIdempotencyScripts
{
    /// <summary>
    /// Returns the script that creates the schema, the table and the cleanup index if they do not exist.
    /// It is safe to run more than once.
    /// </summary>
    /// <param name="schema">The schema name. Must match <see cref="PostgreSqlIdempotencyOptions.Schema"/>.</param>
    /// <param name="tableName">The table name. Must match <see cref="PostgreSqlIdempotencyOptions.TableName"/>.</param>
    /// <returns>The SQL script.</returns>
    /// <exception cref="ArgumentException">A name is not a valid identifier.</exception>
    public static string GetCreateTableScript(
        string schema = PostgreSqlIdempotencyOptions.DefaultSchema,
        string tableName = PostgreSqlIdempotencyOptions.DefaultTableName)
    {
        PostgreSqlIdentifier.Validate(schema, nameof(schema));
        PostgreSqlIdentifier.Validate(tableName, nameof(tableName), PostgreSqlIdentifier.MaxTableNameLength);

        var quotedSchema = PostgreSqlIdentifier.Quote(schema);
        var table = $"{quotedSchema}.{PostgreSqlIdentifier.Quote(tableName)}";
        var primaryKey = PostgreSqlIdentifier.Quote("pk_" + tableName);
        var expiresIndex = PostgreSqlIdentifier.Quote($"ix_{tableName}_expires_at");

        return $"""
            CREATE SCHEMA IF NOT EXISTS {quotedSchema};

            CREATE TABLE IF NOT EXISTS {table} (
                command_type text NOT NULL,
                command_id uuid NOT NULL,
                fingerprint text NOT NULL,
                status smallint NOT NULL,
                claim_token uuid NOT NULL,
                response bytea NULL,
                expires_at timestamptz NOT NULL,
                CONSTRAINT {primaryKey} PRIMARY KEY (command_id, command_type)
            );

            CREATE INDEX IF NOT EXISTS {expiresIndex} ON {table} (expires_at);
            """;
    }
}
