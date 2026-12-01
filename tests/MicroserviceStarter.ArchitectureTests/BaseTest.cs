using System.Reflection;

namespace MicroserviceStarter.ArchitectureTests;

public abstract class BaseTest
{
    protected static readonly Assembly SharedKernelAssembly =
        typeof(MicroserviceStarter.SharedKernel.Error).Assembly;

    protected static readonly Assembly DomainAssembly =
        typeof(MicroserviceStarter.Domain.Products.Product).Assembly;

    protected static readonly Assembly ApplicationAssembly =
        typeof(MicroserviceStarter.Application.DependencyInjection).Assembly;

    protected static readonly Assembly InfrastructureAssembly =
        typeof(MicroserviceStarter.Infrastructure.DependencyInjection).Assembly;
}
