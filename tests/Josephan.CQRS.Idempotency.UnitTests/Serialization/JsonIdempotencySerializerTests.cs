using Josephan.CQRS.Idempotency.Serialization;
using Josephan.CQRS.Idempotency.UnitTests.Support;
using Shouldly;

namespace Josephan.CQRS.Idempotency.UnitTests.Serialization;

public class JsonIdempotencySerializerTests
{
    private readonly JsonIdempotencySerializer _serializer = new();

    [Fact]
    public void RoundTrip_Record_ReturnsEqualValue()
    {
        var original = new OrderResult(Guid.NewGuid(), "Book");

        var bytes = _serializer.Serialize(original);
        var result = _serializer.Deserialize<OrderResult>(bytes);

        result.ShouldBe(original);
    }

    [Fact]
    public void RoundTrip_String_ReturnsEqualValue()
    {
        var bytes = _serializer.Serialize("hello");

        _serializer.Deserialize<string>(bytes).ShouldBe("hello");
    }

    [Fact]
    public void RoundTrip_Guid_ReturnsEqualValue()
    {
        var id = Guid.NewGuid();

        var bytes = _serializer.Serialize(id);

        _serializer.Deserialize<Guid>(bytes).ShouldBe(id);
    }

    [Fact]
    public void RoundTrip_Collection_ReturnsEqualItems()
    {
        var list = new List<int> { 1, 2, 3 };

        var bytes = _serializer.Serialize(list);

        _serializer.Deserialize<List<int>>(bytes).ShouldBe(list);
    }

    [Fact]
    public void RoundTrip_Null_ReturnsNull()
    {
        var bytes = _serializer.Serialize<string?>(null);

        _serializer.Deserialize<string>(bytes).ShouldBeNull();
    }

    [Fact]
    public void Serialize_SameValue_ProducesSameBytes()
    {
        var command = new CreateOrderCommand(Guid.NewGuid(), "Book", 2);

        _serializer.Serialize(command).ShouldBe(_serializer.Serialize(command));
    }

    [Fact]
    public void Serialize_DifferentValues_ProduceDifferentBytes()
    {
        var id = Guid.NewGuid();

        var a = _serializer.Serialize(new CreateOrderCommand(id, "Book", 1));
        var b = _serializer.Serialize(new CreateOrderCommand(id, "Book", 2));

        b.ShouldNotBe(a);
    }
}
