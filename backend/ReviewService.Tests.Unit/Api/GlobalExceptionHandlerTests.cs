using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using Npgsql;
using ReviewService.API.ExceptionHandlers;
using ReviewService.Application.Exceptions;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Tests.Unit.Api;

public class GlobalExceptionHandlerTests
{
    [Theory]
    [InlineData(typeof(CategoryExistsException))]
    [InlineData(typeof(ItemExistsException))]
    [InlineData(typeof(UserExistsException))]
    [InlineData(typeof(CategoryHasItemsException))]
    [InlineData(typeof(UsernameChangeCooldownException))]
    public async Task TryHandleAsync_WithConflictException_ShouldReturnConflict(Type exceptionType)
    {
        const string message = "Conflict message";
        var exception = (Exception)Activator.CreateInstance(exceptionType, message)!;

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        result.Body!.Status.Should().Be(StatusCodes.Status409Conflict);
        result.Body.Detail.Should().Be(message);
        result.Body.Title.Should().NotBeNullOrWhiteSpace();
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithInvalidUsernameException_ShouldReturnBadRequest()
    {
        const string message = "Username must be between 3 and 20 characters.";
        var exception = new InvalidUsernameException(message);

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        result.Body!.Status.Should().Be(StatusCodes.Status400BadRequest);
        result.Body.Detail.Should().Be(message);
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithInvalidProfileImageException_ShouldReturnBadRequest()
    {
        const string message = "Profile photos must be a JPEG, PNG or WebP image.";
        var exception = new InvalidProfileImageException(message);

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        result.Body!.Status.Should().Be(StatusCodes.Status400BadRequest);
        result.Body.Detail.Should().Be(message);
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithInvalidPasswordResetTokenException_ShouldReturnBadRequest()
    {
        var exception = new InvalidPasswordResetTokenException();

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        result.Body!.Status.Should().Be(StatusCodes.Status400BadRequest);
        result.Body.Detail.Should().Be(InvalidPasswordResetTokenException.DefaultMessage);
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithEntityNotFoundException_ShouldReturnNotFound()
    {
        var exception = new EntityNotFoundException("No record found with id 99");

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status404NotFound);
        result.Body!.Status.Should().Be(StatusCodes.Status404NotFound);
        result.Body.Detail.Should().Be("No record found with id 99");
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithForbiddenException_ShouldReturnForbidden()
    {
        const string message = "You can only modify your own reviews";
        var exception = new ForbiddenException(message);

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status403Forbidden);
        result.Body!.Status.Should().Be(StatusCodes.Status403Forbidden);
        result.Body.Detail.Should().Be(message);
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithUnauthorizedAccessException_ShouldReturnInternalServerErrorWithoutDetail()
    {
        var exception = new UnauthorizedAccessException("This message must not leak.");

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        result.Body!.Status.Should().Be(StatusCodes.Status500InternalServerError);
        result.Body.Detail.Should().BeNull();
        AssertLog(result, LogLevel.Error, exception);
    }

    [Fact]
    public async Task TryHandleAsync_WithClientAbortedOperation_ShouldReturn499WithoutBodyOrLogging()
    {
        var result = await HandleAsync(new OperationCanceledException(), requestAborted: true);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(499);
        result.Body.Should().BeNull();
        result.ResponseBody.Should().BeEmpty();
        result.Logger.Invocations.Should().BeEmpty();
    }

    [Fact]
    public async Task TryHandleAsync_WithOperationCanceledExceptionWithoutClientAbort_ShouldReturnInternalServerError()
    {
        var exception = new OperationCanceledException("Cancellation message must not leak.");

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        result.Body!.Detail.Should().BeNull();
        AssertLog(result, LogLevel.Error, exception);
    }

    [Fact]
    public async Task TryHandleAsync_WithUniqueViolation_ShouldReturnConflictWithoutLeakingDatabaseDetail()
    {
        var postgresException = new PostgresException(
            "duplicate key value violates unique constraint \"IX_category_name\"",
            "ERROR",
            "ERROR",
            PostgresErrorCodes.UniqueViolation);
        var exception = new DbUpdateException("An error occurred while saving the entity changes", postgresException);

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status409Conflict);
        result.Body!.Detail.Should().Be("A record with the same value already exists.");
        result.Body.Detail.Should().NotContain("IX_category_name");
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithForeignKeyViolation_ShouldReturnBadRequest()
    {
        var postgresException = new PostgresException(
            "insert or update on table \"review\" violates foreign key constraint \"FK_review_item_ItemId\"",
            "ERROR",
            "ERROR",
            PostgresErrorCodes.ForeignKeyViolation);
        var exception = new DbUpdateException("An error occurred while saving the entity changes", postgresException);

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        result.Body!.Detail.Should().Be("The request references a record that does not exist.");
        result.Body.Detail.Should().NotContain("FK_review_item_ItemId");
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithUnmappedPostgresError_ShouldReturnInternalServerErrorWithoutDetail()
    {
        var postgresException = new PostgresException(
            "relation \"review\" does not exist",
            "ERROR",
            "ERROR",
            PostgresErrorCodes.UndefinedTable);
        var exception = new DbUpdateException("An error occurred while saving the entity changes", postgresException);

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        result.Body!.Detail.Should().BeNull();
        AssertLog(result, LogLevel.Error, exception);
    }

    [Fact]
    public async Task TryHandleAsync_WithInvalidCredentials_ShouldReturnUnauthorized()
    {
        var exception = new InvalidUsernameOrPasswordException("Invalid username or password");

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        result.Body!.Status.Should().Be(StatusCodes.Status401Unauthorized);
        result.Body.Detail.Should().Be("Invalid username or password");
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithInvalidRefreshToken_ShouldReturnUnauthorized()
    {
        var exception = new InvalidRefreshTokenException();

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status401Unauthorized);
        result.Body!.Status.Should().Be(StatusCodes.Status401Unauthorized);
        result.Body.Detail.Should().Be(InvalidRefreshTokenException.DefaultMessage);
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithRoleChangeNotAllowed_ShouldReturnBadRequest()
    {
        var exception = new RoleChangeNotAllowedException("You cannot take away your own administrator role.");

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        result.Body!.Status.Should().Be(StatusCodes.Status400BadRequest);
        result.Body.Detail.Should().Be("You cannot take away your own administrator role.");
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithImageSearchNotAvailable_ShouldReturnBadRequest()
    {
        var exception = new ImageSearchNotAvailableException(
            "Automatic image search is not available for the Books category.");

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status400BadRequest);
        result.Body!.Status.Should().Be(StatusCodes.Status400BadRequest);
        result.Body.Detail.Should().Be("Automatic image search is not available for the Books category.");
        AssertLog(result, LogLevel.Warning);
    }

    [Fact]
    public async Task TryHandleAsync_WithImageSearchUnavailable_ShouldReturnServiceUnavailable()
    {
        var exception = new ImageSearchUnavailableException(
            ImageSearchUnavailableException.NotConfiguredMessage);

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status503ServiceUnavailable);
        result.Body!.Status.Should().Be(StatusCodes.Status503ServiceUnavailable);
        result.Body.Detail.Should().Be(ImageSearchUnavailableException.NotConfiguredMessage);
        AssertLog(result, LogLevel.Error, exception);
    }

    [Fact]
    public async Task TryHandleAsync_WithUnexpectedException_ShouldReturnInternalServerErrorWithoutLeakingMessage()
    {
        var exception = new InvalidOperationException(
            "Failed to open Host=localhost;Database=postgres;Password=supersecret");

        var result = await HandleAsync(exception);

        result.Handled.Should().BeTrue();
        result.StatusCode.Should().Be(StatusCodes.Status500InternalServerError);
        result.Body!.Status.Should().Be(StatusCodes.Status500InternalServerError);
        result.Body.Detail.Should().BeNull();
        AssertLog(result, LogLevel.Error, exception);
    }

    [Fact]
    public async Task TryHandleAsync_ShouldIncludeTraceIdentifierInProblemDetails()
    {
        var result = await HandleAsync(new EntityNotFoundException("Not found"));

        var body = result.Body!;
        body.Extensions["traceId"]!.ToString().Should().Be("test-trace-id");
    }

    private static async Task<HandlerResult> HandleAsync(Exception exception, bool requestAborted = false)
    {
        var logger = new Mock<ILogger<GlobalExceptionHandler>>();
        var handler = new GlobalExceptionHandler(logger.Object);
        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "test-trace-id",
            RequestAborted = new CancellationToken(requestAborted),
            Response = { Body = new MemoryStream() }
        };

        var handled = await handler.TryHandleAsync(httpContext, exception, CancellationToken.None);

        var responseBody = (MemoryStream)httpContext.Response.Body;
        responseBody.Seek(0, SeekOrigin.Begin);
        var body = responseBody.Length == 0
            ? null
            : await JsonSerializer.DeserializeAsync<ProblemDetails>(
                responseBody,
                new JsonSerializerOptions(JsonSerializerDefaults.Web));

        return new HandlerResult(
            handled,
            httpContext.Response.StatusCode,
            body,
            responseBody.ToArray(),
            logger);
    }

    private static void AssertLog(HandlerResult result, LogLevel expectedLevel, Exception? expectedException = null)
    {
        var log = result.Logger.Invocations
            .Should()
            .ContainSingle(invocation => invocation.Method.Name == nameof(ILogger.Log))
            .Which;

        ((LogLevel)log.Arguments[0]!).Should().Be(expectedLevel);
        log.Arguments[3].Should().Be(expectedException);
    }

    private sealed record HandlerResult(
        bool Handled,
        int StatusCode,
        ProblemDetails? Body,
        byte[] ResponseBody,
        Mock<ILogger<GlobalExceptionHandler>> Logger);
}
