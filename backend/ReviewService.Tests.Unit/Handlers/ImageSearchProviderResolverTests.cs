using FluentAssertions;
using ReviewService.Application.Images;
using ReviewService.Application.Models;

namespace ReviewService.Tests.Unit.Handlers;

public class ImageSearchProviderResolverTests
{
    [Fact]
    public void SupportedCategories_ShouldMergeProvidersWithoutDuplicates()
    {
        var sut = new ImageSearchProviderResolver(
            [new StubProvider("Movies", "Series"), new StubProvider("Anime", "movies")]);

        sut.SupportedCategories.Should().Equal("Anime", "Movies", "Series");
    }

    private sealed class StubProvider(params string[] categories) : IImageSearchProvider
    {
        public string SourceName => "Stub";

        public IReadOnlyCollection<string> SupportedCategories { get; } = categories;

        public Task<IReadOnlyCollection<ImageCandidate>> SearchAsync(
            string categoryName,
            string query,
            int limit,
            CancellationToken ct) =>
            Task.FromResult<IReadOnlyCollection<ImageCandidate>>([]);
    }
}
