using Common.ResultOf;
using HealLink.Application.Common.Models;

namespace healLink.Application.Common.Interfaces.Service;

public interface ICurrentUserProvider
{
    ResultOf<CurrentUser> GetCurrentUser();
}