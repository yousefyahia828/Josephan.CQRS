using System.Reflection;
using System.Runtime.CompilerServices;
using Shouldly;

namespace Josephan.CQRS.ArchitectureTests;

public class InternalsTests : BaseTest
{
    [Fact]
    public void Packages_ShouldNot_ShareInternals_WithEachOther()
    {
        var packages = Packages.Select(assembly => assembly.GetName().Name).ToList();

        foreach (var assembly in Packages)
        {
            var friends = assembly
                .GetCustomAttributes<InternalsVisibleToAttribute>()
                .Select(attribute => attribute.AssemblyName.Split(',')[0]);

            friends.Intersect(packages).ShouldBeEmpty(assembly.GetName().Name);
        }
    }
}
