using Microsoft.AspNetCore.Identity;
using MovieList.Application.Ports;

namespace MovieList.Infrastructure.Security;

// ASP.NET Core Identity's hasher: salted PBKDF2, with the settings stored in each hash.
public sealed class PasswordHasher : IPasswordHasher
{
    private static readonly PasswordHasher<object> Hasher = new();
    private static readonly object User = new();

    public string Hash(string password) => Hasher.HashPassword(User, password);

    public bool Verify(string hash, string password) =>
        Hasher.VerifyHashedPassword(User, hash, password) != PasswordVerificationResult.Failed;
}
