using System.ComponentModel.DataAnnotations;
using System.Reflection;
using FluentAssertions;
using ReviewService.Infrastructure.Seed;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Unit.Models;

public class PasswordPolicyTests
{
    [Fact]
    public void RegisterModel_ShouldEnforceTheFullPasswordPolicy()
    {
        PolicyOf<RegisterViewModel>()
            .Should().Be((PasswordPolicy.MinLength, PasswordPolicy.MaxLength));
    }

    [Fact]
    public void LoginModel_ShouldEnforceTheSameMaximum()
    {
        // Sign-in deliberately has no minimum: a password stored before the
        // policy existed must still be accepted, otherwise the account is locked
        // out for reasons the user cannot fix without a reset flow.
        PropertyInfo password = PasswordPropertyOf<LoginViewModel>();

        password.GetCustomAttribute<MaxLengthAttribute>()!.Length
            .Should().Be(PasswordPolicy.MaxLength);
        password.GetCustomAttribute<MinLengthAttribute>()
            .Should().BeNull();
    }

    [Fact]
    public void DemoPassword_ShouldSatisfyTheRegistrationPolicy()
    {
        ReviewServiceSeeder.DemoPassword.Length
            .Should().BeInRange(PasswordPolicy.MinLength, PasswordPolicy.MaxLength);
    }

    [Fact]
    public void PasswordPolicy_ShouldHaveCoherentBounds()
    {
        PasswordPolicy.MinLength.Should().BeGreaterThan(0);
        PasswordPolicy.MaxLength.Should().BeGreaterThan(PasswordPolicy.MinLength);
    }

    private static (int Min, int Max) PolicyOf<T>() where T : class
    {
        PropertyInfo password = PasswordPropertyOf<T>();

        int min = password.GetCustomAttribute<MinLengthAttribute>()!.Length;
        int max = password.GetCustomAttribute<MaxLengthAttribute>()!.Length;

        return (min, max);
    }

    private static PropertyInfo PasswordPropertyOf<T>() where T : class =>
        typeof(T).GetProperty(nameof(RegisterViewModel.Password))!;
}
