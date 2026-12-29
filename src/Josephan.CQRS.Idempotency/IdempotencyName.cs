using System.Reflection;

namespace Josephan.CQRS.Idempotency;

internal static class IdempotencyName
{
    // The shortest limit of the database stores.
    private const int MaxLength = 400;

    public static string Of(Type command)
    {
        var attribute = command.GetCustomAttribute<IdempotencyNameAttribute>(inherit: false);

        if (attribute is null)
        {
            return command.FullName!;
        }

        if (string.IsNullOrWhiteSpace(attribute.Name) || attribute.Name.Length > MaxLength)
        {
            throw new InvalidOperationException(
                $"The idempotency name of {command.FullName} must have 1 to {MaxLength} characters.");
        }

        return attribute.Name;
    }
}
