using System.Reflection;
using Shouldly;

namespace Josephan.CQRS.ArchitectureTests;

public class ProviderIsolationTests : BaseTest
{
    private static void ShouldNotReference(Assembly source, params Assembly[] forbidden)
    {
        var references = source.GetReferencedAssemblies().Select(reference => reference.Name).ToList();

        foreach (var target in forbidden)
        {
            references.ShouldNotContain(target.GetName().Name, source.GetName().Name);
        }
    }

    [Fact]
    public void Abstractions_ShouldNot_Reference_ProvidersOrIntegrations()
    {
        foreach (var assembly in new[] { CoreAssembly, UnitOfWorkAssembly, IdempotencyAssembly })
        {
            ShouldNotReference(
                assembly, PostgreSqlAssembly, SqlServerAssembly, AspNetCoreAssembly, EntityFrameworkAssembly);
        }
    }

    [Fact]
    public void Integrations_ShouldNot_Reference_EachOther()
    {
        ShouldNotReference(PostgreSqlAssembly, SqlServerAssembly, AspNetCoreAssembly, EntityFrameworkAssembly);
        ShouldNotReference(SqlServerAssembly, PostgreSqlAssembly, AspNetCoreAssembly, EntityFrameworkAssembly);
        ShouldNotReference(AspNetCoreAssembly, PostgreSqlAssembly, SqlServerAssembly, EntityFrameworkAssembly);
    }
}
