namespace Josephan.CQRS.Idempotency;

/// <summary>
/// Converts commands and responses to bytes and back.
/// </summary>
/// <remarks>
/// The serialized command is hashed to build the fingerprint, so serializing the same value must
/// always produce the same bytes.
/// </remarks>
public interface IIdempotencySerializer
{
    /// <summary>
    /// Serializes <paramref name="value"/>.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <returns>The serialized bytes.</returns>
    byte[] Serialize<T>(T value);

    /// <summary>
    /// Deserializes a value previously produced by <see cref="Serialize{T}"/>.
    /// </summary>
    /// <typeparam name="T">The type of the value.</typeparam>
    /// <param name="data">The serialized bytes.</param>
    /// <returns>The deserialized value.</returns>
    T? Deserialize<T>(byte[] data);
}
