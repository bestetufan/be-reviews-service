using FluentAssertions;
using Moq;
using ReviewService.Application.Categories;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class UpdateCategoryHandlerTests
{
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Mock<ICategoryRepository> _repositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task HandleAsync_WithNameUsedByAnotherCategory_ShouldThrowCategoryExistsException()
    {
        var category = new CategoryBuilder().WithId(2).WithName("Movies").Build();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(2, CancellationToken.None))
            .ReturnsAsync(category);

        _repositoryMock
            .Setup(r => r.AnyByNameAsync("Books", 2, CancellationToken.None))
            .ReturnsAsync(true);

        var sut = new UpdateCategoryHandler(_timeProviderMock.Object, _repositoryMock.Object);

        Func<Task> action = () => sut.HandleAsync(
            2,
            new CategoryUpdateModel { Name = "Books" },
            CancellationToken.None);

        await action.Should().ThrowAsync<CategoryExistsException>();
        category.Name.Should().Be("Movies");
    }

    [Fact]
    public async Task HandleAsync_WithValidRequest_ShouldUpdateNameAndSave()
    {
        var category = new CategoryBuilder().WithId(2).WithName("Movies").Build();
        var updatedAt = TestData.Timestamp.AddDays(1);

        _repositoryMock
            .Setup(r => r.GetByIdAsync(2, CancellationToken.None))
            .ReturnsAsync(category);

        _repositoryMock
            .Setup(r => r.AnyByNameAsync("Books", 2, CancellationToken.None))
            .ReturnsAsync(false);

        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(updatedAt);

        _repositoryMock
            .Setup(r => r.SaveChangesAsync(CancellationToken.None))
            .Returns(Task.CompletedTask);

        var sut = new UpdateCategoryHandler(_timeProviderMock.Object, _repositoryMock.Object);

        await sut.HandleAsync(
            2,
            new CategoryUpdateModel { Name = "Books" },
            CancellationToken.None);

        category.Name.Should().Be("Books");
        category.UpdatedAt.Should().Be(updatedAt);
        category.Id.Should().Be(2);
        category.CreatedAt.Should().Be(TestData.Timestamp);
    }
}
