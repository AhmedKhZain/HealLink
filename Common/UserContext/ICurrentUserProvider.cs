using System.Security.Claims;

namespace Common.UserContext;

public interface ICurrentUserProvider
{
    CurrentUser? GetCurrentUser();

}
public record CurrentUser(
    Guid? Id,
    string? FullName,
    string? Email,
    UserIP? UserIP,
    IReadOnlyList<string> Roles,
    IReadOnlyList<Claim> Claims
)
{
    public override string ToString()
    {
        return $"ID: {Id}, Name: {FullName}, Email: {Email}, Role: {Roles}" +
            $"\nFrom IP: {UserIP}" +
            $"\nClaims: [{string.Join("\n", Claims.Select(c => $"{c.Type}: {c.Value}"))}]";
    }
    public bool IsAuthenticated => Id.HasValue;

    public bool IsInRole(string role) =>
        Roles.Any(r => r == role);

    public IReadOnlyList<string> GetClaimValues(string claimType) =>
        Claims.Where(c => c.Type == claimType)
              .Select(c => c.Value)
              .ToArray();

    public IReadOnlyList<Claim> GetClaims(string claimType) =>
        Claims.Where(c => c.Type == claimType)
              .ToArray();
    public IReadOnlyList<string> GetRoles() =>
        Roles.ToArray();

    public IReadOnlyList<Claim> GetClaims() =>
        Claims.ToArray();
}
public record UserIP(byte[] AddressBytes)
{
    public override string ToString()
    {
        if (AddressBytes == null || AddressBytes.Length == 0)
            return "0.0.0.0";

        if (AddressBytes.Length == 4)
        {
            return $"{AddressBytes[0]}.{AddressBytes[1]}.{AddressBytes[2]}.{AddressBytes[3]}";
        }

        var segments = new string[8];
        for (int i = 0; i < 8; i++)
        {
            segments[i] = ((AddressBytes[i * 2] << 8) + AddressBytes[i * 2 + 1]).ToString("x");
        }
        return string.Join(":", segments);
    }

    public static UserIP FromString(string value)
    {
        if (System.Net.IPAddress.TryParse(value, out var ipAddress))
        {
            return new UserIP(ipAddress.GetAddressBytes());
        }
        return new UserIP(new byte[] { 127, 0, 0, 1 });
    }
}