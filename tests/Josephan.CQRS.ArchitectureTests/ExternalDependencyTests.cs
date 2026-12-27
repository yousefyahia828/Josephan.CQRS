using System.Reflection;
using Shouldly;

namespace Josephan.CQRS.ArchitectureTests;

/// <summary>
/// Checks assembly references directly: the compiler emits one only when a library is really used.
/// </summary>
public class ExternalDependencyTests : BaseTest
{
    private const string EntityFramework = "Microsoft.EntityFrameworkCore";
    private const string Npgsql = "Npgsql";

    private static IEnumerable<string> References(Assembly assembly, string prefix)
        => assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith(prefix, StringComparison.Ordinal));

    [Fact]
    public void Abstractions_ShouldNot_Reference_EntityFrameworkOrNpgsql()
    {
        foreach (var assembly in new[] { CoreAssembly, UnitOfWorkAssembly, IdempotencyAssembly })
        {
            References(assembly, EntityFramework).ShouldBeEmpty(assembly.GetName().Name);
            References(assembly, Npgsql).ShouldBeEmpty(assembly.GetName().Name);
        }
    }

    [Fact]
    public void OnlyTheAspNetCorePackage_Should_Reference_AspNetCore()
    {
        foreach (var assembly in Packages.Where(a => a != AspNetCoreAssembly))
        {
            References(assembly, "Microsoft.AspNetCore").ShouldBeEmpty(assembly.GetName().Name);
        }
    }

    [Fact]
    public void OnlyTheSqlServerPackage_Should_Reference_SqlClient()
    {
        foreach (var assembly in Packages.Where(a => a != SqlServerAssembly))
        {
            References(assembly, "Microsoft.Data.SqlClient").ShouldBeEmpty(assembly.GetName().Name);
        }

        References(SqlServerAssembly, Npgsql).ShouldBeEmpty();
        References(SqlServerAssembly, EntityFramework).ShouldBeEmpty();
    }

    [Fact]
    public void PostgreSqlProvider_ShouldNot_Reference_EntityFramework()
        => References(PostgreSqlAssembly, EntityFramework).ShouldBeEmpty();

    [Fact]
    public void EntityFrameworkProvider_ShouldNot_Reference_Npgsql()
        => References(EntityFrameworkAssembly, Npgsql).ShouldBeEmpty();
}
