using System.Net;
using FluentAssertions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using ReviewService.API.Extensions;

namespace ReviewService.Tests.Unit.Api;

/// <summary>
/// The rate limiter keys on the client address, so the trust list for
/// forwarded headers is security-relevant: it decides which peer may replace
/// that address. These tests pin that an explicit list replaces the framework
/// loopback defaults instead of adding to them.
/// </summary>
public class ForwardedHeadersExtensionsTests
{
    [Fact]
    public void AddConfiguredForwardedHeaders_WhenEnabled_ShouldTrustOnlyTheConfiguredPeers()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ForwardedHeaders:Enabled"] = "true",
            ["ForwardedHeaders:ForwardLimit"] = "2",
            ["ForwardedHeaders:KnownProxies:0"] = "10.0.0.5",
            ["ForwardedHeaders:KnownIPNetworks:0"] = "192.168.20.0/24"
        });

        var options = provider
            .GetRequiredService<IOptions<ForwardedHeadersOptions>>()
            .Value;

        options.ForwardedHeaders.Should().Be(ForwardedHeaders.XForwardedFor);
        options.ForwardLimit.Should().Be(2);
        options.KnownProxies.Should().BeEquivalentTo([IPAddress.Parse("10.0.0.5")]);
        options.KnownIPNetworks.Should().ContainSingle();
        options.KnownIPNetworks.Single().BaseAddress.Should()
            .Be(IPAddress.Parse("192.168.20.0"));
        options.KnownIPNetworks.Single().PrefixLength.Should().Be(24);
    }

    [Fact]
    public void AddConfiguredForwardedHeaders_WhenDisabled_ShouldLeaveTheMiddlewareOff()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ForwardedHeaders:Enabled"] = "false"
        });

        provider.GetService<IOptions<ForwardedHeadersOptions>>().Should().BeNull();
    }

    [Fact]
    public void AddConfiguredForwardedHeaders_WithAnInvalidNetwork_ShouldFailAtStartup()
    {
        using var provider = BuildProvider(new Dictionary<string, string?>
        {
            ["ForwardedHeaders:Enabled"] = "true",
            ["ForwardedHeaders:KnownIPNetworks:0"] = "not-a-network"
        });

        Action act = () =>
        {
            _ = provider
                .GetRequiredService<IOptions<ForwardedHeadersOptions>>()
                .Value;
        };

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*KnownIPNetworks*not-a-network*");
    }

    private static ServiceProvider BuildProvider(
        Dictionary<string, string?> values)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(values)
            .Build();

        var services = new ServiceCollection();
        services.AddConfiguredForwardedHeaders(configuration);

        return services.BuildServiceProvider();
    }
}
