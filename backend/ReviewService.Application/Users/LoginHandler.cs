using ReviewService.Application.Models;
using ReviewService.Application.Repositories;
using ReviewService.Application.Services;
using ReviewService.Domain.Exceptions;

namespace ReviewService.Application.Users;

public class LoginHandler
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenService _jwtTokenService;

    public LoginHandler(IUserRepository userRepository, IJwtTokenService jwtTokenService)
    {
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
    }

    public async Task<AuthTokens> HandleAsync(LoginViewModel model, CancellationToken ct)
    {
        var user = await _userRepository.LoginAsync(model.Email, model.Password, ct);

        // The password was right, so this message does not reveal anything the
        // caller did not already know: it only says the address still has to be
        // confirmed, and the client offers the activation mail again.
        if (!user.IsEmailConfirmed)
        {
            throw new EmailNotConfirmedException();
        }

        return _jwtTokenService.GenerateTokens(user);
    }
}
