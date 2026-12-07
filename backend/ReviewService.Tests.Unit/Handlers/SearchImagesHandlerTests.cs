using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using ReviewService.Application.Exceptions;
using ReviewService.Application.Images;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class SearchImagesHandlerTests : IDisposable
{
    private readonly Mock<ICategoryRepository> _categoryRepositoryMock = new(MockBehavior.Strict);

    private readonly MemoryCache _cache = new(new MemoryCacheOptions());

    public void Dispose()
    {
        _cache.Dispose();
    }

    [Fact]
    public async Task HandleAsync_ShouldAskTheProviderWithTheTrimmedQueryAndTheCandidateLimit()
    {
        _categoryRepositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(new CategoryBuilder().WithId(1).WithName("Movies").Build());

        var provider = new StubProvider("Movies", Candidate("Dune", 2021));
        var sut = CreateHandler(provider);

        var result = await sut.HandleAsync(1, "  dune  ", CancellationToken.None);

        provider.Calls.Should().ContainSingle();
        provider.Calls[0].CategoryName.Should().Be("Movies");
        provider.Calls[0].Query.Should().Be("dune");
        provider.Calls[0].Limit.Should().Be(SearchImagesHandler.MaxCandidates);

        result.Should().ContainSingle();
        result.Single().Title.Should().Be("Dune");
        result.Single().Year.Should().Be(2021);
        result.Single().ImageUrl.Should().Be("https://images.example.com/dune.jpg");
        result.Single().SourceName.Should().Be("Stub");
        result.Single().ExternalId.Should().Be("7");
    }

    [Fact]
    public async Task HandleAsync_WhenTheSameTermIsRepeated_ShouldAnswerFromTheCache()
    {
        _categoryRepositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(new CategoryBuilder().WithId(1).WithName("Movies").Build());

        var provider = new StubProvider("Movies", Candidate("Dune", 2021));
        var sut = CreateHandler(provider);

        var first = await sut.HandleAsync(1, "Dune", CancellationToken.None);
        var second = await sut.HandleAsync(1, " dune ", CancellationToken.None);

        provider.Calls.Should().ContainSingle();
        _categoryRepositoryMock.Verify(
            r => r.GetByIdAsync(1, CancellationToken.None),
            Times.Once);
        second.Should().BeEquivalentTo(first);
    }

    [Fact]
    public async Task HandleAsync_WhenWhitespaceAndCaseDiffer_ShouldUseTheSameCacheEntry()
    {
        _categoryRepositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(new CategoryBuilder().WithId(1).WithName("Movies").Build());

        var provider = new StubProvider("Movies", Candidate("Animal Farm", 1945));
        var sut = CreateHandler(provider);

        await sut.HandleAsync(1, "Animal Farm", CancellationToken.None);
        await sut.HandleAsync(1, " animal   FARM ", CancellationToken.None);

        provider.Calls.Should().ContainSingle();
    }

    private SearchImagesHandler CreateHandler(params IImageSearchProvider[] providers)
    {
        return new SearchImagesHandler(
            _categoryRepositoryMock.Object,
            new ImageSearchProviderResolver(providers),
            _cache);
    }

    private static ImageCandidate Candidate(string title, int? year) => new()
    {
        Title = title,
        Year = year,
        ImageUrl = "https://images.example.com/dune.jpg",
        SourceName = "Stub",
        ExternalId = "7"
    };

    private sealed class StubProvider(
        string category,
        params ImageCandidate[] candidates) : IImageSearchProvider
    {
        public List<(string CategoryName, string Query, int Limit)> Calls { get; } = [];

        public string SourceName => "Stub";

        public IReadOnlyCollection<string> SupportedCategories { get; } = [category];

        public Task<IReadOnlyCollection<ImageCandidate>> SearchAsync(
            string categoryName,
            string query,
            int limit,
            CancellationToken ct)
        {
            Calls.Add((categoryName, query, limit));

            return Task.FromResult<IReadOnlyCollection<ImageCandidate>>(candidates);
        }
    }
}
