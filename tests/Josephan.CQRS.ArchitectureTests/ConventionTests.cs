using Josephan.CQRS.Idempotency;
using Josephan.CQRS.UnitOfWork;
using Shouldly;
using System.Runtime.CompilerServices;

namespace Josephan.CQRS.ArchitectureTests;

public class ConventionTests : BaseTest
{
    private static IEnumerable<Type> PackageTypes
        => Packages
            .SelectMany(assembly => assembly.GetTypes())
            .Where(type => !type.IsDefined(typeof(CompilerGeneratedAttribute), inherit: false));

    [Fact]
    public void ConcreteClasses_Should_BeSealed()
        => PackageTypes
            .Where(type => type is { IsClass: true, IsAbstract: false, IsSealed: false })
            .ShouldBeEmpty();

    [Fact]
    public void Interfaces_Should_StartWithI()
        => PackageTypes
            .Where(type => type.IsInterface && !type.Name.StartsWith('I'))
            .ShouldBeEmpty();

    [Fact]
    public void Exceptions_Should_HaveTheExceptionSuffix()
        => PackageTypes
            .Where(type => type.IsAssignableTo(typeof(Exception)) && !type.Name.EndsWith("Exception"))
            .ShouldBeEmpty();

    [Theory]
    [InlineData(typeof(IIdempotencyStore))]
    [InlineData(typeof(IIdempotencySerializer))]
    [InlineData(typeof(IUnitOfWork))]
    public void Implementations_Should_NotBePublic(Type contract)
        => PackageTypes
            .Where(type => type.IsClass && type.IsAssignableTo(contract) && type.IsVisible)
            .ShouldBeEmpty();
}
