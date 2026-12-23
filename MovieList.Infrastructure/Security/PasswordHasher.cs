using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using MovieList.Application.Ports;

namespace MovieList.Infrastructure.Security;

// ASP.NET Core Identity's hasher: salted PBKDF2 with SHA-512, with the settings stored in each hash.
public sealed class PasswordHasher : IPasswordHasher
{
    private static readonly PasswordHasher<object> Hasher = new(Options.Create(new PasswordHasherOptions
    {
        // OWASP's recommended work factor for PBKDF2 with SHA-512. The default is 100,000.
        IterationCount = 210_000,
    }));

    private static readonly object User = new();
    private static readonly string Decoy = Hasher.HashPassword(User, Guid.NewGuid().ToString());

    public string Hash(string password) => Hasher.HashPassword(User, password);

    public bool Verify(string? hash, string password)
    {
        var matches = Hasher.VerifyHashedPassword(User, hash ?? Decoy, password) != PasswordVerificationResult.Failed;
        return hash is not null && matches;
    }
}
