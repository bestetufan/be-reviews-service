using Microsoft.Extensions.DependencyInjection;
using ReviewService.Application.Images;

namespace ReviewService.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers every use case in the Application assembly. A use case is a
    /// concrete class whose name ends with <c>Handler</c>; it is scoped, like the
    /// repositories it depends on.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        foreach (var handler in UseCaseTypes())
        {
            services.AddScoped(handler);
        }

        // Not a use case (its name ends with Resolver), so the convention above
        // leaves it alone: the one explicit registration the image search needs.
        services.AddScoped<ImageSearchProviderResolver>();

        return services;
    }

    private static IEnumerable<Type> UseCaseTypes() =>
        typeof(DependencyInjection).Assembly
            .GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false }
                           && type.Name.EndsWith("Handler", StringComparison.Ordinal));
}
