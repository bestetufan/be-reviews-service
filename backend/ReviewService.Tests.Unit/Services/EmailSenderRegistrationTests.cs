using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ReviewService.Application.Services;
using ReviewService.Infrastructure;
using ReviewService.Infrastructure.Email;

namespace ReviewService.Tests.Unit.Services;

public class EmailSenderRegistrationTests
{
    [Fact]
    public void AddInfrastructure_InProduction_ShouldOnlyResolveMailKitEmailSender()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Environment.EnvironmentName = Environments.Production;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "smtp.example.test",
            ["Smtp:FromAddress"] = "reviews@example.test"
        });
        builder.Services.AddInfrastructure(builder.Environment);
        using var provider = builder.Services.BuildServiceProvider();

        provider.GetRequiredService<IEmailSender>()
            .Should().BeOfType<MailKitEmailSender>();
        provider.GetService<ConsoleEmailSender>().Should().BeNull();
    }

    [Fact]
    public void AddInfrastructure_InDevelopmentWithoutSmtp_ShouldFallBackToConsole()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Environment.EnvironmentName = Environments.Development;
        builder.Services.AddInfrastructure(builder.Environment);
        using var provider = builder.Services.BuildServiceProvider();

        provider.GetRequiredService<IEmailSender>()
            .Should().BeOfType<ConsoleEmailSender>();
    }

    [Fact]
    public void AddInfrastructure_WithInvalidSmtpSettings_ShouldFailStartupValidation()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Environment.EnvironmentName = Environments.Production;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "",
            ["Smtp:FromAddress"] = ""
        });
        builder.Services.AddInfrastructure(builder.Environment);
        using var provider = builder.Services.BuildServiceProvider();

        var validate = () => provider.GetRequiredService<IStartupValidator>().Validate();

        validate.Should().Throw<OptionsValidationException>()
            .Which.Failures.Should().Contain(message => message.Contains("Smtp:Host"));
    }

    [Fact]
    public void AddInfrastructure_WithValidSmtpSettings_ShouldPassStartupValidation()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Environment.EnvironmentName = Environments.Production;
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Smtp:Host"] = "smtp.example.test",
            ["Smtp:Port"] = "587",
            ["Smtp:FromAddress"] = "reviews@example.test"
        });
        builder.Services.AddInfrastructure(builder.Environment);
        using var provider = builder.Services.BuildServiceProvider();

        var validate = () => provider.GetRequiredService<IStartupValidator>().Validate();

        validate.Should().NotThrow();
    }
}
