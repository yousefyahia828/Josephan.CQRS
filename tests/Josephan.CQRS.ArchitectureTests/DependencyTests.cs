using ArchUnitNET.xUnitV3;

namespace Josephan.CQRS.ArchitectureTests;

public class DependencyTests : BaseTest
{
    [Fact]
    public void CorePackage_ShouldNot_DependOn_AnyDecoratingPackage()
    {
        Types()
            .That()
            .ResideInAssembly(CoreAssembly)
            .Should()
            .NotDependOnAnyTypesThat().ResideInAssembly(
                UnitOfWorkAssembly, IdempotencyAssembly, PostgreSqlAssembly, EntityFrameworkAssembly,
                SqlServerAssembly, AspNetCoreAssembly)
            .Check(Architecture);
    }

    [Fact]
    public void UnitOfWork_ShouldNot_DependOn_IdempotencyOrProviders()
    {
        Types()
            .That()
            .ResideInAssembly(UnitOfWorkAssembly)
            .Should()
            .NotDependOnAnyTypesThat().ResideInAssembly(
                IdempotencyAssembly, PostgreSqlAssembly, EntityFrameworkAssembly,
                SqlServerAssembly, AspNetCoreAssembly)
            .Check(Architecture);
    }

    [Fact]
    public void Idempotency_ShouldNot_DependOn_Providers()
    {
        Types()
            .That()
            .ResideInAssembly(IdempotencyAssembly)
            .Should()
            .NotDependOnAnyTypesThat().ResideInAssembly(
                PostgreSqlAssembly, EntityFrameworkAssembly,
                SqlServerAssembly, AspNetCoreAssembly)
            .Check(Architecture);
    }

    [Fact]
    public void PostgreSql_ShouldNot_DependOn_EntityFrameworkUnitOfWork()
    {
        Types()
            .That()
            .ResideInAssembly(PostgreSqlAssembly)
            .Should()
            .NotDependOnAnyTypesThat().ResideInAssembly(
                EntityFrameworkAssembly, SqlServerAssembly, AspNetCoreAssembly)
            .Check(Architecture);
    }

    [Fact]
    public void EntityFrameworkUnitOfWork_ShouldNot_DependOn_Idempotency()
    {
        Types()
            .That()
            .ResideInAssembly(EntityFrameworkAssembly)
            .Should()
            .NotDependOnAnyTypesThat().ResideInAssembly(
                IdempotencyAssembly, PostgreSqlAssembly,
                SqlServerAssembly, AspNetCoreAssembly)
            .Check(Architecture);
    }

    [Fact]
    public void SqlServer_ShouldNot_DependOn_EntityFrameworkUnitOfWorkOrOtherIntegrations()
    {
        Types()
            .That()
            .ResideInAssembly(SqlServerAssembly)
            .Should()
            .NotDependOnAnyTypesThat().ResideInAssembly(
                EntityFrameworkAssembly, PostgreSqlAssembly, AspNetCoreAssembly)
            .Check(Architecture);
    }

    [Fact]
    public void AspNetCore_ShouldNot_DependOn_ProvidersOrEntityFramework()
    {
        Types()
            .That()
            .ResideInAssembly(AspNetCoreAssembly)
            .Should()
            .NotDependOnAnyTypesThat().ResideInAssembly(
                PostgreSqlAssembly, SqlServerAssembly, EntityFrameworkAssembly)
            .Check(Architecture);
    }
}
