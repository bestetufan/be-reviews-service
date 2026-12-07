using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using ReviewService.Application.Exceptions;
using ReviewService.Domain.Exceptions;

namespace ReviewService.API.ExceptionHandlers;

public class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException && httpContext.RequestAborted.IsCancellationRequested)
        {
            httpContext.Response.StatusCode = 499;
            return true;
        }

        var (statusCode, detail) = Map(exception);

        var problemDetails = new ProblemDetails
        {
            Title = "An error occurred while processing your request",
            Status = statusCode,
            Detail = detail
        };
        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;

        if (statusCode >= StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(
                exception,
                "Request failed with {StatusCode} for {Method} {Path}",
                statusCode,
                httpContext.Request.Method,
                httpContext.Request.Path);
        }
        else
        {
            _logger.LogWarning(
                "Request failed with {StatusCode} for {Method} {Path}",
                statusCode,
                httpContext.Request.Method,
                httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = problemDetails.Status.Value;

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);
        return true;
    }

    private static (int StatusCode, string? Detail) Map(Exception exception) => exception switch
    {
        InvalidGenreNameException or InvalidUsernameException
            => (StatusCodes.Status400BadRequest, exception.Message),

        ConflictException
            => (StatusCodes.Status409Conflict, exception.Message),

        InvalidUsernameOrPasswordException or InvalidRefreshTokenException
            => (StatusCodes.Status401Unauthorized, exception.Message),

        // The password was right, the address is not confirmed yet. Not a 401:
        // the credentials are valid, and the client can offer the activation
        // mail again instead of asking for the password.
        EmailNotConfirmedException
            => (StatusCodes.Status403Forbidden, exception.Message),

        // An expired, used or unknown activation token all answer with one
        // message, like the reset token does.
        InvalidEmailVerificationTokenException
            => (StatusCodes.Status400BadRequest, exception.Message),

        // An expired, used or unknown reset token all answer with one message.
        // The request itself is well formed, so this is a bad request, not a 401
        // that would suggest the caller needs to sign in.
        InvalidPasswordResetTokenException
            => (StatusCodes.Status400BadRequest, exception.Message),

        // A refused role change is a bad request, not a missing permission: the
        // caller is an administrator already, the payload asks for something the
        // API does not allow.
        RoleChangeNotAllowedException
            => (StatusCodes.Status400BadRequest, exception.Message),

        // The category exists, but no provider claims it: the client asked for
        // something the API deliberately does not offer.
        ImageSearchNotAvailableException
            => (StatusCodes.Status400BadRequest, exception.Message),

        // An upload that is empty, too large, or not one of the accepted image
        // types. Its message is written for the client.
        InvalidProfileImageException
            => (StatusCodes.Status400BadRequest, exception.Message),

        // The provider is missing a key or cannot answer. Not the caller's fault,
        // so it is a service-unavailable, and the message is a fixed sentence.
        ImageSearchUnavailableException
            => (StatusCodes.Status503ServiceUnavailable, exception.Message),

        EntityNotFoundException
            => (StatusCodes.Status404NotFound, exception.Message),

        ForbiddenException
            => (StatusCodes.Status403Forbidden, exception.Message),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.UniqueViolation } }
            => (StatusCodes.Status409Conflict, "A record with the same value already exists."),

        DbUpdateException { InnerException: PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation } }
            => (StatusCodes.Status400BadRequest, "The request references a record that does not exist."),

        // Anything unmapped is a bug. Never surface its message: it can contain
        // SQL, file paths, connection strings, or other internal details.
        _ => (StatusCodes.Status500InternalServerError, null)
    };
}
