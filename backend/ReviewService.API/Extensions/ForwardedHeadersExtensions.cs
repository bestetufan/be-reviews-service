using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace ReviewService.API.Extensions;

/// <summary>
/// Trusts the proxy addresses listed under <c>ForwardedHeaders</c> so the rate
/// limiter can partition on the browser address instead of the address of the
/// server that relayed the request. The section is disabled by default; an
/// operator opts in once the proxy in front of the API is known.
/// </summary>
public static class ForwardedHeadersExtensions
{
    public const string SectionName = "ForwardedHeaders";

    public static IServiceCollection AddConfiguredForwardedHeaders(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var section = configuration.GetSection(SectionName);

        if (!section.GetValue<bool>("Enabled"))
        {
            return services;
        }

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            // Only the client address matters here: the rate limiter reads it,
            // and the API does not build absolute links from the scheme.
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor;
            options.ForwardLimit = section.GetValue("ForwardLimit", 1);

            var proxies = ReadList(section, "KnownProxies");
            var networks = ReadList(section, "KnownIPNetworks");

            // With no explicit list the framework's loopback defaults stay in
            // place. A configured list replaces them, so a deployment never
            // keeps trusting the build machine's loopback by accident.
            if (proxies.Length == 0 && networks.Length == 0)
            {
                return;
            }

            options.KnownProxies.Clear();
            options.KnownIPNetworks.Clear();

            foreach (var value in proxies)
            {
                if (!IPAddress.TryParse(value, out var proxy))
                {
                    throw new InvalidOperationException(
                        $"{SectionName}:KnownProxies contains an invalid IP address: {value}");
                }

                options.KnownProxies.Add(proxy);
            }

            foreach (var value in networks)
            {
                if (!System.Net.IPNetwork.TryParse(value, out var network))
                {
                    throw new InvalidOperationException(
                        $"{SectionName}:KnownIPNetworks contains an invalid network: {value}");
                }

                options.KnownIPNetworks.Add(network);
            }
        });

        return services;
    }

    private static string[] ReadList(IConfigurationSection section, string key) =>
        section.GetSection(key).Get<string[]>() ?? [];
}
