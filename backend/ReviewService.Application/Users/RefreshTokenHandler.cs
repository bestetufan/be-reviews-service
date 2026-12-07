using ReviewService.Domain.Entities;
using ReviewService.Application.Exceptions;
using ReviewService.Domain.Exceptions;
using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;

namespace ReviewService.Application.Users;

public class RefreshTokenHandler
{
    private readonly IJwtTokenService _jwtTokenService;
    private readonly IUserRepository _userRepository;

    public RefreshTokenHandler(IJwtTokenService jwtTokenService, IUserRepository userRepository)
    {
        _jwtTokenService = jwtTokenService;
        _userRepository = userRepository;
    }

    public async Task<AuthTokens> HandleAsync(string refreshToken, CancellationToken ct)
    {
        var identity = _jwtTokenService.ReadRefreshTokenIdentity(refreshToken);

        User user;
        try
        {
            // The role inside the refresh token can be seven days old, so the new
            // pair is signed from the stored user: a promotion or a demotion then
            // reaches the client on its next refresh instead of a week later.
            user = await _userRepository.GetByIdAsync(identity.UserId, ct);
        }
        catch (EntityNotFoundException)
        {
            // The account was removed while its refresh token was still valid.
            // A tombstoned account (DeletedAt set) is reported as missing by the
            // repository, so deletion also refuses every later refresh.
            throw new InvalidRefreshTokenException();
        }

        // A password reset or a role change rotates the stamp, which invalidates
        // every refresh token issued before it.
        if (!SecurityStampComparer.Matches(identity.SecurityStamp, user.SecurityStamp))
        {
            throw new InvalidRefreshTokenException();
        }

        return _jwtTokenService.GenerateTokens(user);
    }
}
