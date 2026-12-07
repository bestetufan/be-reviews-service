using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using ReviewService.API.Controllers;
using ReviewService.Application.Categories;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Controllers;

public class CategoryControllerTests
{
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Mock<ICategoryRepository> _repositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IItemRepository> _itemRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IReviewRepository> _reviewRepositoryMock = new(MockBehavior.Strict);
    private readonly CategoryController _sut;

    public CategoryControllerTests()
    {
        // The controllers are wired to the real use cases; only the repositories are fakes.
        _sut = new CategoryController(
            new GetCategoriesHandler(_repositoryMock.Object),
            new GetCategoryByIdHandler(_repositoryMock.Object),
            new GetCategoryItemsHandler(_itemRepositoryMock.Object, _reviewRepositoryMock.Object),
            new CreateCategoryHandler(_timeProviderMock.Object, _repositoryMock.Object),
            new UpdateCategoryHandler(_timeProviderMock.Object, _repositoryMock.Object),
            new DeleteCategoryHandler(_repositoryMock.Object, _itemRepositoryMock.Object));
    }

    [Fact]
    public async Task GetById_WithValidRequestAndNotExistingData_ShouldThrowEntityNotFoundException()
    {
        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync((Category?)null);

        Func<Task> action = () => _sut.GetById(1, CancellationToken.None);

        await action.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task GetItemsByCategoryId_WithValidRequest_ShouldReturnsOk()
    {
        var expectedItemList = new List<Item>
        {
            new ItemBuilder()
                .WithId(1)
                .WithName("some name")
                .WithDescription("some description")
                .InCategory(1, "some category name")
                .Build(),
            new ItemBuilder()
                .WithId(2)
                .WithName("some other name")
                .WithDescription("some other description")
                .InCategory(2, "some other category name")
                .WithCreatedAt(TestData.Timestamp.AddMinutes(1))
                .WithUpdatedAt(TestData.Timestamp.AddMinutes(2))
                .Build()
        };

        _itemRepositoryMock
            .Setup(r => r.GetByCategoryIdAsync(1, CancellationToken.None))
            .ReturnsAsync(expectedItemList);

        _reviewRepositoryMock
            .Setup(r => r.GetRatingSummariesAsync(
                It.Is<IReadOnlyCollection<long>>(ids => ids.SequenceEqual(new long[] { 1, 2 })),
                CancellationToken.None))
            .ReturnsAsync([]);

        var result = await _sut.GetItemsByCategoryId(1, CancellationToken.None);

        var objectResult = result.Result.Should().NotBeNull()
            .And.BeOfType<OkObjectResult>().Which;

        objectResult.StatusCode.Should().Be(StatusCodes.Status200OK);

        var expectedResult = new List<ItemViewModel>
        {
            new()
            {
                Id = 1,
                Name = "some name",
                Description = "some description",
                CategoryId = 1,
                CategoryName = "some category name"
            },
            new()
            {
                Id = 2,
                Name = "some other name",
                Description = "some other description",
                CategoryId = 2,
                CategoryName = "some other category name"
            }
        };

        objectResult.Value.Should().BeEquivalentTo(expectedResult);
    }

    [Fact]
    public async Task Update_WithValidRequestAndExistingData_ShouldThrowCategoryExistsException()
    {
        var category = new CategoryBuilder()
            .WithId(1)
            .WithName("some name")
            .Build();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(category);

        _repositoryMock
            .Setup(r => r.AnyByNameAsync("some name", 1, CancellationToken.None))
            .ReturnsAsync(true);

        var request = new CategoryUpdateModel
        {
            Name = "some name",
        };

        Func<Task> action = () => _sut.Update(1, request, CancellationToken.None);

        await action.Should().ThrowAsync<CategoryExistsException>();
    }

    [Fact]
    public async Task Delete_WhenCategoryStillHasItems_ShouldRefuseWithASentence()
    {
        var category = new CategoryBuilder()
            .WithId(1)
            .WithName("some name")
            .Build();

        _repositoryMock
            .Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(category);

        _itemRepositoryMock
            .Setup(r => r.AnyByCategoryIdAsync(1, CancellationToken.None))
            .ReturnsAsync(true);

        Func<Task> action = () => _sut.Delete(1, CancellationToken.None);

        // The message says that items exist; it deliberately carries no count,
        // because the check is an Any and the number would be extra work.
        await action.Should().ThrowAsync<CategoryHasItemsException>()
            .WithMessage(CategoryHasItemsException.DefaultMessage);
    }

}
