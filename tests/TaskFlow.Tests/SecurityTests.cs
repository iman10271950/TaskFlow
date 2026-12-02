using System.IdentityModel.Tokens.Jwt;
using Microsoft.Extensions.Options;
using TaskFlow.Domain;
using TaskFlow.Domain.Entities;
using TaskFlow.Infrastructure.Security;

namespace TaskFlow.Tests;

public class SecurityTests
{
    [Fact]
    public void Hasher_verifies_correct_password_and_rejects_wrong_one()
    {
        var hasher = new Pbkdf2PasswordHasher();
        var hash = hasher.Hash("correct horse battery");
        Assert.True(hasher.Verify("correct horse battery", hash));
        Assert.False(hasher.Verify("wrong", hash));
    }

    [Fact]
    public void Hasher_uses_a_random_salt()
    {
        var hasher = new Pbkdf2PasswordHasher();
        Assert.NotEqual(hasher.Hash("same-password"), hasher.Hash("same-password"));
    }

    [Fact]
    public void Hasher_returns_false_for_malformed_hash()
    {
        var hasher = new Pbkdf2PasswordHasher();
        Assert.False(hasher.Verify("x", "not-a-valid-hash"));
    }

    [Fact]
    public void Access_token_contains_subject_email_and_role()
    {
        var options = Options.Create(new JwtOptions { Secret = new string('k', 40) });
        var service = new JwtTokenService(options, new SystemClock());
        var user = new User("admin@example.com", "hash", UserRole.Admin);

        var token = service.CreateAccessToken(user);
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token.Value);

        Assert.Equal(user.Id.ToString(), parsed.Subject);
        Assert.Equal("Admin", parsed.Claims.First(c => c.Type == "role").Value);
        Assert.Equal("admin@example.com", parsed.Claims.First(c => c.Type == "email").Value);
    }

    [Fact]
    public void Refresh_tokens_are_random_and_hash_is_deterministic()
    {
        var service = new JwtTokenService(Options.Create(new JwtOptions { Secret = new string('k', 40) }), new SystemClock());
        var a = service.GenerateRefreshToken();
        var b = service.GenerateRefreshToken();
        Assert.NotEqual(a, b);
        Assert.Equal(service.HashToken(a), service.HashToken(a));
        Assert.NotEqual(a, service.HashToken(a));
    }
}
