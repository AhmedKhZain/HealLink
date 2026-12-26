using Common.ResultOf;
using MediatR;

namespace healLink.Application.Authentication.Commands.ConfirmEmail;

public record ConfirmEmailCommand(string Email, string Token, Guid UserId) : IRequest<ResultOf<Done>>;

