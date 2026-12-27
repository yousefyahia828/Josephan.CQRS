using System.Diagnostics;
using System.Text.RegularExpressions;

namespace Josephan.CQRS.Idempotency.PostgreSql;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal static class PostgreSqlIdentifier
{
    public const int MaxLength = 63;

    // "pk_" + name and "ix_" + name + "_expires_at" must still fit in 63 characters.
    public const int MaxTableNameLength = 48;

    private static readonly Regex Pattern = new(
        @"^[A-Za-z_][A-Za-z0-9_]*\z",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static void Validate(string value, string paramName, int maxLength = MaxLength)
    {
        if (string.IsNullOrEmpty(value) || value.Length > maxLength || !Pattern.IsMatch(value))
        {
            throw new ArgumentException(
                $"'{value}' is not a valid PostgreSQL identifier here. Use letters, digits and underscores, " +
                $"start with a letter or underscore, and use at most {maxLength} characters.",
                paramName);
        }
    }

    public static string Quote(string identifier) => "\"" + identifier + "\"";
}
