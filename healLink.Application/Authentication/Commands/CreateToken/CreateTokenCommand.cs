using Common.ResultOf;
using MediatR;

namespace healLink.Application.Authentication.Commands.CreateToken;

public record CreateTokenCommand(string Email, string Type) : IRequest<ResultOf<Done>>;


