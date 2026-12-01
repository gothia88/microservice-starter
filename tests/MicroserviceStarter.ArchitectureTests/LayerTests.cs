using System.Reflection;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace MicroserviceStarter.ArchitectureTests;

public class LayerTests : BaseTest
{
    [Fact]
    public void SharedKernel_ShouldNotDependOn_AnyOtherProject()
    {
        AssertNoDependency(SharedKernelAssembly,
            "MicroserviceStarter.Domain",
            "MicroserviceStarter.Application",
            "MicroserviceStarter.Infrastructure",
            "MicroserviceStarter.Api");
    }

    [Fact]
    public void Domain_ShouldNotDependOn_Application_Infrastructure_Api()
    {
        AssertNoDependency(DomainAssembly,
            "MicroserviceStarter.Application",
            "MicroserviceStarter.Infrastructure",
            "MicroserviceStarter.Api");
    }

    [Fact]
    public void Application_ShouldNotDependOn_Infrastructure_Api()
    {
        AssertNoDependency(ApplicationAssembly,
            "MicroserviceStarter.Infrastructure",
            "MicroserviceStarter.Api");
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOn_Api()
    {
        AssertNoDependency(InfrastructureAssembly, "MicroserviceStarter.Api");
    }

    private static void AssertNoDependency(Assembly assembly, params string[] forbiddenDependencies)
    {
        foreach (string dependency in forbiddenDependencies)
        {
            TestResult result = Types.InAssembly(assembly)
                .Should()
                .NotHaveDependencyOn(dependency)
                .GetResult();

            result.IsSuccessful
                .ShouldBeTrue($"Assembly '{assembly.GetName().Name}' must not depend on '{dependency}'.");
        }
    }
}
