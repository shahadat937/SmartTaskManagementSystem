using Microsoft.AspNetCore.Identity;
using SmartTaskManagement.Application.Interfaces;

namespace SmartTaskManagement.Infrastructure.Identity;

// Wraps ASP.NET Core Identity's PBKDF2-based hasher (salted, iteration-tuned, no external deps needed).
public class PasswordHasher : IPasswordHasher
{
    private readonly PasswordHasher<object> _hasher = new();
    private static readonly object DummyUser = new();

    public string Hash(string password) => _hasher.HashPassword(DummyUser, password);

    public bool Verify(string password, string hash)
    {
        var result = _hasher.VerifyHashedPassword(DummyUser, hash, password);
        return result is PasswordVerificationResult.Success or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
