using System.Reflection;
using FluentAssertions;
using ReviewService.Application.Categories;
using ReviewService.Infrastructure.Repositories;
using ReviewService.Domain.Entities;

namespace ReviewService.Tests.Architecture;

public class LayeringTests
{
    private static IEnumerable<string?> ReferencedAssemblyNames(Assembly assembly) =>
        assembly.GetReferencedAssemblies().Select(reference => reference.Name);

    [Fact]
    public void Application_ShouldNotDependOnInfrastructureOrApi()
    {
        // API -> Application -> Domain. Use cases must not reach into either outer layer.
        ReferencedAssemblyNames(typeof(GetCategoriesHandler).Assembly)
            .Should().NotContain(new[] { "ReviewService.API", "ReviewService.Infrastructure" });
    }

    [Fact]
    public void Infrastructure_ShouldDependOnApplicationAndDomain()
    {
        var references = ReferencedAssemblyNames(typeof(ItemRepository).Assembly);

        references.Should().Contain(new[] { "ReviewService.Application", "ReviewService.Domain" });
        references.Should().NotContain("ReviewService.API");
    }

    [Fact]
    public void Domain_ShouldNotDependOnApplicationInfrastructureOrApi()
    {
        ReferencedAssemblyNames(typeof(Category).Assembly)
            .Should().NotContain(new[] { "ReviewService.API", "ReviewService.Application", "ReviewService.Infrastructure" });
    }
}
