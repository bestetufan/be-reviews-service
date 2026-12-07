using FluentAssertions;
using Moq;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.UserLists;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Handlers;

public class UserListHandlerTests
{
    private readonly Mock<TimeProvider> _timeProviderMock = new();
    private readonly Mock<IItemRepository> _itemRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IUserListRepository> _userListRepositoryMock = new(MockBehavior.Strict);

    [Fact]
    public async Task CreateList_WithANameTheUserAlreadyUses_ShouldThrowUserListExistsException()
    {
        _userListRepositoryMock
            .Setup(r => r.AnyByNameAsync(1, "Favorites", null, CancellationToken.None))
            .ReturnsAsync(true);

        var sut = new CreateUserListHandler(_timeProviderMock.Object, _userListRepositoryMock.Object);

        Func<Task> action = () => sut.HandleAsync(
            1,
            new UserListCreateModel { Name = "  Favorites  " },
            CancellationToken.None);

        await action.Should().ThrowAsync<UserListExistsException>();
    }

    [Fact]
    public async Task CreateList_WithAValidName_ShouldTrimItAndReturnTheNewList()
    {
        _userListRepositoryMock
            .Setup(r => r.AnyByNameAsync(1, "Favorites", null, CancellationToken.None))
            .ReturnsAsync(false);

        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _userListRepositoryMock
            .Setup(r => r.AddAsync(
                It.Is<UserList>(list => list.Name == "Favorites" && list.UserId == 1),
                CancellationToken.None))
            .ReturnsAsync(7);

        var sut = new CreateUserListHandler(_timeProviderMock.Object, _userListRepositoryMock.Object);

        var result = await sut.HandleAsync(
            1,
            new UserListCreateModel { Name = "  Favorites  " },
            CancellationToken.None);

        result.Id.Should().Be(7);
        result.Name.Should().Be("Favorites");
        result.CreatedAt.Should().Be(TestData.Timestamp);
    }

    [Fact]
    public async Task UpdateList_WhenAnotherUserOwnsIt_ShouldThrowEntityNotFoundException()
    {
        _userListRepositoryMock
            .Setup(r => r.GetByIdAsync(7, CancellationToken.None))
            .ReturnsAsync(BuildList(7, userId: 2));

        var sut = new UpdateUserListHandler(_timeProviderMock.Object, _userListRepositoryMock.Object);

        Func<Task> action = () => sut.HandleAsync(
            7,
            userId: 1,
            new UserListUpdateModel { Name = "Favorites" },
            CancellationToken.None);

        await action.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task AddItem_ToAnotherUsersList_ShouldThrowEntityNotFoundException()
    {
        _userListRepositoryMock
            .Setup(r => r.GetByIdAsync(7, CancellationToken.None))
            .ReturnsAsync(BuildList(7, userId: 2));

        var sut = new AddUserListItemHandler(
            _timeProviderMock.Object,
            _itemRepositoryMock.Object,
            _userListRepositoryMock.Object);

        Func<Task> action = () => sut.HandleAsync(7, userId: 1, itemId: 3, CancellationToken.None);

        await action.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task AddItem_WithAnUnknownItem_ShouldThrowEntityNotFoundException()
    {
        _userListRepositoryMock
            .Setup(r => r.GetByIdAsync(7, CancellationToken.None))
            .ReturnsAsync(BuildList(7, userId: 1));

        _itemRepositoryMock
            .Setup(r => r.GetByIdAsync(3, CancellationToken.None))
            .ReturnsAsync((Item?)null);

        var sut = new AddUserListItemHandler(
            _timeProviderMock.Object,
            _itemRepositoryMock.Object,
            _userListRepositoryMock.Object);

        Func<Task> action = () => sut.HandleAsync(7, userId: 1, itemId: 3, CancellationToken.None);

        await action.Should().ThrowAsync<EntityNotFoundException>();
    }

    [Fact]
    public async Task AddItem_WhenTheListAlreadyHoldsIt_ShouldThrowUserListItemExistsException()
    {
        _userListRepositoryMock
            .Setup(r => r.GetByIdAsync(7, CancellationToken.None))
            .ReturnsAsync(BuildList(7, userId: 1));

        _itemRepositoryMock
            .Setup(r => r.GetByIdAsync(3, CancellationToken.None))
            .ReturnsAsync(new ItemBuilder().WithId(3).Build());

        _userListRepositoryMock
            .Setup(r => r.GetItemAsync(7, 3, CancellationToken.None))
            .ReturnsAsync(new UserListItem
            {
                Id = 11,
                UserListId = 7,
                ItemId = 3,
                CreatedAt = TestData.Timestamp
            });

        var sut = new AddUserListItemHandler(
            _timeProviderMock.Object,
            _itemRepositoryMock.Object,
            _userListRepositoryMock.Object);

        Func<Task> action = () => sut.HandleAsync(7, userId: 1, itemId: 3, CancellationToken.None);

        await action.Should().ThrowAsync<UserListItemExistsException>();
    }

    [Fact]
    public async Task AddItem_WithAValidItem_ShouldPersistTheEntry()
    {
        _userListRepositoryMock
            .Setup(r => r.GetByIdAsync(7, CancellationToken.None))
            .ReturnsAsync(BuildList(7, userId: 1));

        _itemRepositoryMock
            .Setup(r => r.GetByIdAsync(3, CancellationToken.None))
            .ReturnsAsync(new ItemBuilder().WithId(3).Build());

        _userListRepositoryMock
            .Setup(r => r.GetItemAsync(7, 3, CancellationToken.None))
            .ReturnsAsync((UserListItem?)null);

        _timeProviderMock
            .Setup(r => r.GetUtcNow())
            .Returns(TestData.Timestamp);

        _userListRepositoryMock
            .Setup(r => r.AddItemAsync(
                It.Is<UserListItem>(entry =>
                    entry.UserListId == 7
                    && entry.ItemId == 3
                    && entry.CreatedAt == TestData.Timestamp),
                CancellationToken.None))
            .Returns(Task.CompletedTask);

        var sut = new AddUserListItemHandler(
            _timeProviderMock.Object,
            _itemRepositoryMock.Object,
            _userListRepositoryMock.Object);

        await sut.HandleAsync(7, userId: 1, itemId: 3, CancellationToken.None);

        _userListRepositoryMock.Verify(
            r => r.AddItemAsync(It.IsAny<UserListItem>(), CancellationToken.None),
            Times.Once);
    }

    private static UserList BuildList(long id, long userId) => new()
    {
        Id = id,
        Name = "Favorites",
        UserId = userId,
        CreatedAt = TestData.Timestamp
    };
}
