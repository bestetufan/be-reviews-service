using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using ReviewService.API.Controllers;
using ReviewService.Application.Options;
using ReviewService.Application.Reviews;
using ReviewService.Application.Users;
using ReviewService.Application.UserLists;
using ReviewService.Application.Watchlists;
using ReviewService.Application.Exceptions;
using ReviewService.Domain.Entities;
using ReviewService.Domain.Exceptions;
using ReviewService.Domain.Models;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Tests.Unit.Builders;

namespace ReviewService.Tests.Unit.Controllers;

public class UserControllerTests
{
    private readonly Mock<IUserRepository> _repositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IEmailVerificationRepository> _verificationRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IEmailQueue> _emailQueueMock = new(MockBehavior.Strict);
    private readonly Mock<IReviewRepository> _reviewRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IWatchlistRepository> _watchlistRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IUserListRepository> _userListRepositoryMock = new(MockBehavior.Strict);
    private readonly Mock<IJwtTokenService> _tokenServiceMock = new(MockBehavior.Strict);
    private readonly Mock<IProfileImageStorage> _imageStorageMock = new(MockBehavior.Strict);
    private readonly Mock<IPasswordService> _passwordServiceMock = new();

    private readonly UserController _sut;

    public UserControllerTests()
    {
        // The controller is wired to the real use cases; only the repositories are fakes.
        _sut = new UserController(
            new LoginHandler(_repositoryMock.Object, _tokenServiceMock.Object),
            new RefreshTokenHandler(_tokenServiceMock.Object, _repositoryMock.Object),
            new RegisterHandler(
                _repositoryMock.Object,
                _verificationRepositoryMock.Object,
                _emailQueueMock.Object,
                TimeProvider.System,
                Options.Create(new EmailVerificationOptions()),
                Options.Create(new FrontendOptions())),
            new GetCurrentUserHandler(_repositoryMock.Object),
            new GetPublicUserProfileHandler(_repositoryMock.Object),
            new SearchUsersHandler(_repositoryMock.Object),
            new UpdateUsernameHandler(_repositoryMock.Object, TimeProvider.System),
            new UpdateProfileImageHandler(
                TimeProvider.System,
                _repositoryMock.Object,
                _imageStorageMock.Object),
            new DeleteProfileImageHandler(
                TimeProvider.System,
                _repositoryMock.Object,
                _imageStorageMock.Object),
            new DeleteAccountHandler(
                _repositoryMock.Object,
                _passwordServiceMock.Object,
                _imageStorageMock.Object,
                TimeProvider.System,
                NullLogger<DeleteAccountHandler>.Instance),
            new GetUserReviewsHandler(_reviewRepositoryMock.Object),
            new GetUserWatchlistHandler(_watchlistRepositoryMock.Object, _reviewRepositoryMock.Object),
            new GetUserListsHandler(_userListRepositoryMock.Object, _reviewRepositoryMock.Object))
        {
            ControllerContext =
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                    {
                        new Claim(ClaimTypes.NameIdentifier, "1")
                    }, "mock auth"))
                }
            }
        };
    }

    [Fact]
    public async Task Refresh_WithValidRefreshToken_ShouldReturnNewTokenPair()
    {
        var expectedTokens = new AuthTokens("new access token", "new refresh token");
        var user = new UserBuilder().WithId(1).Build();

        _tokenServiceMock.Setup(r => r.ReadRefreshTokenIdentity("old refresh token"))
            .Returns(new RefreshTokenIdentity(1, user.SecurityStamp));
        _repositoryMock.Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(user);
        _tokenServiceMock.Setup(r => r.GenerateTokens(user))
            .Returns(expectedTokens);

        IActionResult result = await _sut.Refresh(new RefreshTokenViewModel
        {
            RefreshToken = "old refresh token"
        }, CancellationToken.None);

        var objectResult = result.Should().BeOfType<OkObjectResult>().Which;

        objectResult.StatusCode.Should().Be(StatusCodes.Status200OK);
        objectResult.Value.Should().BeEquivalentTo(new
        {
            access_token = expectedTokens.AccessToken,
            refresh_token = expectedTokens.RefreshToken
        });
    }

    [Fact]
    public async Task Refresh_AfterAPasswordReset_ShouldThrowInvalidRefreshTokenException()
    {
        var user = new UserBuilder().WithId(1).WithSecurityStamp("new stamp").Build();

        _tokenServiceMock.Setup(r => r.ReadRefreshTokenIdentity("old refresh token"))
            .Returns(new RefreshTokenIdentity(1, "old stamp"));
        _repositoryMock.Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ReturnsAsync(user);

        Func<Task> action = () => _sut.Refresh(new RefreshTokenViewModel
        {
            RefreshToken = "old refresh token"
        }, CancellationToken.None);

        await action.Should().ThrowAsync<InvalidRefreshTokenException>();
    }

    [Fact]
    public async Task Refresh_WithInvalidRefreshToken_ShouldThrowInvalidRefreshTokenException()
    {
        _tokenServiceMock.Setup(r => r.ReadRefreshTokenIdentity("bad token"))
            .Throws(new InvalidRefreshTokenException());

        Func<Task> action = () => _sut.Refresh(new RefreshTokenViewModel
        {
            RefreshToken = "bad token"
        }, CancellationToken.None);

        await action.Should().ThrowAsync<InvalidRefreshTokenException>();
    }

    [Fact]
    public async Task Refresh_ForADeletedAccount_ShouldThrowInvalidRefreshTokenException()
    {
        _tokenServiceMock.Setup(r => r.ReadRefreshTokenIdentity("old refresh token"))
            .Returns(new RefreshTokenIdentity(1, "stamp"));
        _repositoryMock.Setup(r => r.GetByIdAsync(1, CancellationToken.None))
            .ThrowsAsync(new EntityNotFoundException());

        Func<Task> action = () => _sut.Refresh(new RefreshTokenViewModel
        {
            RefreshToken = "old refresh token"
        }, CancellationToken.None);

        await action.Should().ThrowAsync<InvalidRefreshTokenException>();
    }

    [Fact]
    public async Task GetReviewsById_WithValidRequest_ShouldReturnsOk()
    {
        var expectedReviews = new List<Review>
        {
            new ReviewBuilder()
                .WithId(1)
                .WithRating(4)
                .ForUser(1)
                .OnItem(2)
                .Build(),
            new ReviewBuilder()
                .WithId(2)
                .ForUser(2)
                .OnItem(3)
                .Build()
        };

        _reviewRepositoryMock
            .Setup(r => r.GetByUserIdAsync(1, CancellationToken.None))
            .ReturnsAsync(expectedReviews);

        var result = await _sut.GetReviews(CancellationToken.None);

        var objectResult = result.Result.Should().NotBeNull()
            .And.BeOfType<OkObjectResult>().Which;

        objectResult.StatusCode.Should().Be(StatusCodes.Status200OK);

        var expectedResult = new List<ReviewViewModel>
        {
            new()
            {
                Id = 1,
                Title = "some title",
                Review = "some review",
                Rating = 4,
                CreatedAt = TestData.Timestamp,
                UserId = 1,
                ItemId = 2
            },
            new()
            {
                Id = 2,
                Title = "some title",
                Review = "some review",
                Rating = 5,
                CreatedAt = TestData.Timestamp,
                UserId = 2,
                ItemId = 3
            }
        };

        objectResult.Value.Should().BeEquivalentTo(expectedResult);
    }

}
