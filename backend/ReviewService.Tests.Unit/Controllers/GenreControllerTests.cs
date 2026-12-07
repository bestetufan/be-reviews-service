using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ReviewService.API.Controllers;
using ReviewService.Application.Genres;
using ReviewService.Application.Items;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Tests.Unit.Controllers;

public class GenreControllerTests
{
    private readonly Mock<IItemRepository> _repositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IGenreRepository> _genreRepositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task DeleteGenre_WhenItemsExist_ShouldThrowGenericConflictWithoutCounting()
    {
        const long genreId = 1;
        var genre = new Genre { Id = genreId, Name = "Drama", NormalizedName = "drama" };
        _genreRepositoryMock
            .Setup(r => r.GetByIdAsync(genreId, CancellationToken.None))
            .ReturnsAsync(genre);
        _repositoryMock
            .Setup(r => r.AnyByGenreIdAsync(genreId, CancellationToken.None))
            .ReturnsAsync(true);

        var handler = new DeleteGenreHandler(
            _genreRepositoryMock.Object,
            _repositoryMock.Object);
        Func<Task> act = () => handler.HandleAsync(genreId, CancellationToken.None);

        var exception = await act.Should().ThrowAsync<GenreHasItemsException>();

        exception.WithMessage(GenreHasItemsException.DefaultMessage);
        _genreRepositoryMock.Verify(
            r => r.CountItemsAsync(genreId, CancellationToken.None),
            Times.Never);
    }
}
