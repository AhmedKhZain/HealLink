using Common.ResultOf;

using MediatR;
using HealLink.Application.Authentication.Common;

namespace HealLink.Application.Authentication.Commands.Register;

public record RegisterCommand(
    string FullName,
    string ShowName,
    string Email,
    string Password) : IRequest<ResultOf<AuthenticationResult>>;