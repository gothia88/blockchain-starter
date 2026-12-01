using System.Reflection;
using NetArchTest.Rules;
using Shouldly;
using Xunit;

namespace BlockchainStarter.ArchitectureTests;

public class LayerTests
{
    private static readonly Assembly SharedKernelAssembly = typeof(BlockchainStarter.SharedKernel.Error).Assembly;
    private static readonly Assembly DomainAssembly = typeof(BlockchainStarter.Domain.Blocks.Block).Assembly;
    private static readonly Assembly ApplicationAssembly = typeof(BlockchainStarter.Application.DependencyInjection).Assembly;
    private static readonly Assembly InfrastructureAssembly = typeof(BlockchainStarter.Infrastructure.DependencyInjection).Assembly;

    [Fact]
    public void SharedKernel_ShouldNotDependOn_AnyOtherLayer()
    {
        AssertNoDependency(
            SharedKernelAssembly,
            "BlockchainStarter.Domain",
            "BlockchainStarter.Application",
            "BlockchainStarter.Infrastructure",
            "BlockchainStarter.Api",
            "BlockchainStarter.Web");
    }

    [Fact]
    public void Domain_ShouldNotDependOn_OuterLayers()
    {
        AssertNoDependency(
            DomainAssembly,
            "BlockchainStarter.Application",
            "BlockchainStarter.Infrastructure",
            "BlockchainStarter.Api",
            "BlockchainStarter.Web");
    }

    [Fact]
    public void Application_ShouldNotDependOn_InfrastructureOrHosts()
    {
        AssertNoDependency(
            ApplicationAssembly,
            "BlockchainStarter.Infrastructure",
            "BlockchainStarter.Api",
            "BlockchainStarter.Web");
    }

    [Fact]
    public void Infrastructure_ShouldNotDependOn_Hosts()
    {
        AssertNoDependency(
            InfrastructureAssembly,
            "BlockchainStarter.Api",
            "BlockchainStarter.Web");
    }

    private static void AssertNoDependency(Assembly assembly, params string[] forbidden)
    {
        foreach (string dependency in forbidden)
        {
            TestResult result = Types.InAssembly(assembly)
                .Should()
                .NotHaveDependencyOn(dependency)
                .GetResult();

            result.IsSuccessful.ShouldBeTrue(
                $"Assembly '{assembly.GetName().Name}' must not depend on '{dependency}'.");
        }
    }
}
