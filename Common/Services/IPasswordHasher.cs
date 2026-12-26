using Common.Errors;
using Common.ResultOf;

namespace Common.Services
{
    public interface IPasswordHasher
    {
        ResultOf<string> HashPassword(string password);
        bool IsCorrectPassword(string password, string hash);
    }
}
