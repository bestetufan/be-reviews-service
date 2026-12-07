using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using ReviewService.Application;
using ReviewService.Application.Categories;

namespace ReviewService.Tests.Architecture;

public class ApplicationRegistrationTests
{
    [Fact]
    public void AddApplication_ShouldRegisterEveryHandler()
    {
        var services = new ServiceCollection();

        services.AddApplication();

        var handlers = typeof(GetCategoriesHandler).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
                           && type.Name.EndsWith("Handler", StringComparison.Ordinal))
            .ToArray();

        // Guards the convention: a new use case is picked up without touching Program.cs.
        handlers.Should().NotBeEmpty();
        handlers.Should().OnlyContain(handler => services.Any(descriptor => descriptor.ServiceType == handler));
    }
}
