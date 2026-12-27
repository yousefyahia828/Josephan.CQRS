using System.Diagnostics;
using System.Text.Json;

namespace Josephan.CQRS.Idempotency.Serialization;

[DebuggerStepThrough]
[DebuggerNonUserCode]
internal sealed class JsonIdempotencySerializer : IIdempotencySerializer
{
    private static readonly JsonSerializerOptions SerializerOptions = new();

    public byte[] Serialize<T>(T value)
        => JsonSerializer.SerializeToUtf8Bytes(value, SerializerOptions);

    public T? Deserialize<T>(byte[] data)
        => JsonSerializer.Deserialize<T>(data, SerializerOptions);
}