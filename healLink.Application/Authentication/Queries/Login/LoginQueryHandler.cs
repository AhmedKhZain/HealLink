using Common.ResultOf;

using MediatR;
using HealLink.Application.Authentication.Common;
using Common.Services;
using healLink.Application.Common.Interfaces.Service;
using healLink.Application.Common.Interfaces.Repositories;


namespace HealLink.Application.Authentication.Queries.Login;

public class LoginQueryHandler(
    ITokenGenerator _tokenGenerator,
    IPasswordHasher _passwordHasher,
    IUsersRepository _usersRepository)
        : IRequestHandler<LoginQuery, ResultOf<AuthenticationResult>>
{
    public async Task<ResultOf<AuthenticationResult>> Handle(LoginQuery query, CancellationToken cancellationToken)
    {
        var user = await _usersRepository.GetByEmailAsync(query.Email);

        return user is null || !user.IsCorrectPasswordHash(query.Password, _passwordHasher)
            ? AuthenticationErrors.InvalidCredentials
            : new AuthenticationResult(user, _tokenGenerator.GenerateJwtToken(user));
    }
}