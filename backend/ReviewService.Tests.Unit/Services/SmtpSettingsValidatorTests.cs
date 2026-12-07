using FluentAssertions;
using Microsoft.Extensions.Hosting;
using Moq;
using ReviewService.Infrastructure.Options;

namespace ReviewService.Tests.Unit.Services;

public class SmtpSettingsValidatorTests
{
    private readonly SmtpSettingsValidator _validator = CreateValidator(Environments.Production);

    [Fact]
    public void Validate_WithCompleteSettings_ShouldSucceed()
    {
        _validator.Validate(null, ValidSettings()).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithoutHost_ShouldNameTheHost()
    {
        var settings = ValidSettings();
        settings.Host = " ";

        Failures(settings).Should().Contain("Smtp:Host is required.");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65536)]
    public void Validate_WithPortOutOfRange_ShouldNameThePort(int port)
    {
        var settings = ValidSettings();
        settings.Port = port;

        Failures(settings).Should().Contain("Smtp:Port must be between 1 and 65535.");
    }

    [Theory]
    [InlineData(1)]
    [InlineData(65535)]
    public void Validate_WithPortOnTheBoundary_ShouldSucceed(int port)
    {
        var settings = ValidSettings();
        settings.Port = port;

        _validator.Validate(null, settings).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithoutFromAddress_ShouldNameTheAddress()
    {
        var settings = ValidSettings();
        settings.FromAddress = "";

        Failures(settings).Should().Contain("Smtp:FromAddress is required.");
    }

    [Theory]
    [InlineData("not-an-address")]
    [InlineData("no-reply@")]
    [InlineData("no-reply.example.test")]
    [InlineData("Review Service <no-reply@example.test>")]
    public void Validate_WithInvalidFromAddress_ShouldNameTheAddress(string address)
    {
        var settings = ValidSettings();
        settings.FromAddress = address;

        Failures(settings).Should().Contain("Smtp:FromAddress must be a valid email address.");
    }

    [Fact]
    public void Validate_WithUsernameButNoPassword_ShouldNameThePassword()
    {
        var settings = ValidSettings();
        settings.Username = "smtp-user";

        Failures(settings).Should().Contain("Smtp:Password is required when Smtp:Username is set.");
    }

    [Fact]
    public void Validate_WithUsernameAndPassword_ShouldSucceed()
    {
        var settings = ValidSettings();
        settings.Username = "smtp-user";
        settings.Password = "app-password";

        _validator.Validate(null, settings).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithPasswordButNoUsername_ShouldSucceed()
    {
        var settings = ValidSettings();
        settings.Password = "app-password";

        _validator.Validate(null, settings).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_ShouldReportEveryMissingSetting()
    {
        var settings = new SmtpSettings { Port = 0 };

        Failures(settings).Should().BeEquivalentTo(new[]
        {
            "Smtp:Host is required.",
            "Smtp:Port must be between 1 and 65535.",
            "Smtp:FromAddress is required."
        });
    }

    [Fact]
    public void Validate_InDevelopmentWithoutSmtp_ShouldAllowTheConsoleFallback()
    {
        var validator = CreateValidator(Environments.Development);

        validator.Validate(null, new SmtpSettings()).Succeeded.Should().BeTrue();
    }

    [Fact]
    public void Validate_InDevelopmentWithAPartialSection_ShouldStillFail()
    {
        var validator = CreateValidator(Environments.Development);
        var settings = new SmtpSettings { Host = "smtp.example.test" };

        validator.Validate(null, settings).Failures!
            .Should().Contain("Smtp:FromAddress is required.");
    }

    private string[] Failures(SmtpSettings settings) =>
        _validator.Validate(null, settings).Failures!.ToArray();

    private static SmtpSettingsValidator CreateValidator(string environmentName)
    {
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(e => e.EnvironmentName).Returns(environmentName);

        return new SmtpSettingsValidator(environment.Object);
    }

    private static SmtpSettings ValidSettings() => new()
    {
        Host = "smtp.example.test",
        Port = 587,
        FromAddress = "no-reply@example.test",
        FromName = "Review Service"
    };
}
