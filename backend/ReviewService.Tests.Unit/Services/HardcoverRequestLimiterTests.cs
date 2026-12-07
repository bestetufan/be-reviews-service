using FluentAssertions;
using ReviewService.Infrastructure.Images;

namespace ReviewService.Tests.Unit.Services;

public class HardcoverRequestLimiterTests
{
    [Fact]
    public void Limits_ShouldStayBelowThePublishedHardcoverLimits()
    {
        HardcoverRequestLimiter.MaxRequestsPerMinute.Should().BeLessThanOrEqualTo(60);
        HardcoverRequestLimiter.MaxConcurrentRequests.Should().BeLessThanOrEqualTo(4);
    }

    [Fact]
    public async Task WaitAsync_ShouldNotStartTheFiftyFirstRequestInTheSameMinute()
    {
        using var limiter = new HardcoverRequestLimiter(TimeProvider.System);

        for (var index = 0; index < HardcoverRequestLimiter.MaxRequestsPerMinute; index++)
        {
            await limiter.WaitAsync(CancellationToken.None);
            limiter.Release();
        }

        using var cancellation = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        Func<Task> fifthFirst = () => limiter.WaitAsync(cancellation.Token);

        await fifthFirst.Should().ThrowAsync<OperationCanceledException>();
    }
}
