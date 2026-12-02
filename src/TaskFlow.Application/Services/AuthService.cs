using TaskFlow.Application.Abstractions;
using TaskFlow.Application.Dtos;
using TaskFlow.Domain;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Services;

public class AuthService(
    IUserRepository users,
    IRefreshTokenRepository refreshTokens,
    IPasswordHasher hasher,
    ITokenService tokens,
    IClock clock,
    IUnitOfWork uow)
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            throw new DomainException("Password must be at least 8 characters.");

        var email = Normalize(request.Email);
        if (await users.EmailExistsAsync(email, ct))
            throw new ConflictException("This email is already registered.");

        var user = new User(email, hasher.Hash(request.Password));
        await users.AddAsync(user, ct);
        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var user = await users.GetByEmailAsync(Normalize(request.Email), ct);
        if (user is null || !hasher.Verify(request.Password, user.PasswordHash))
            throw new UnauthorizedException("Invalid email or password.");

        return await IssueTokensAsync(user, ct);
    }

    /// <summary>Refresh-token rotation: the presented token is revoked and a new pair is issued.</summary>
    public async Task<AuthResponse> RefreshAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var stored = await refreshTokens.GetByHashAsync(tokens.HashToken(request.RefreshToken), ct);
        if (stored is null || !stored.IsActive(clock.UtcNow))
            throw new UnauthorizedException("Invalid or expired refresh token.");

        var user = await users.GetByIdAsync(stored.UserId, ct)
                   ?? throw new UnauthorizedException("Invalid or expired refresh token.");

        stored.Revoke(clock.UtcNow);
        return await IssueTokensAsync(user, ct);
    }

    public async Task LogoutAsync(RefreshRequest request, CancellationToken ct = default)
    {
        var stored = await refreshTokens.GetByHashAsync(tokens.HashToken(request.RefreshToken), ct);
        if (stored is null) return;
        stored.Revoke(clock.UtcNow);
        await uow.SaveChangesAsync(ct);
    }

    /// <summary>Creates the first admin account if it does not exist yet (used at startup from configuration).</summary>
    public async Task EnsureAdminAsync(string email, string password, CancellationToken ct = default)
    {
        var normalized = Normalize(email);
        if (await users.EmailExistsAsync(normalized, ct)) return;
        await users.AddAsync(new User(normalized, hasher.Hash(password), UserRole.Admin), ct);
        await uow.SaveChangesAsync(ct);
    }

    private async Task<AuthResponse> IssueTokensAsync(User user, CancellationToken ct)
    {
        var access = tokens.CreateAccessToken(user);
        var rawRefresh = tokens.GenerateRefreshToken();
        var entity = new RefreshToken(user.Id, tokens.HashToken(rawRefresh), clock.UtcNow.Add(tokens.RefreshTokenLifetime));

        await refreshTokens.AddAsync(entity, ct);
        await uow.SaveChangesAsync(ct); // one save: new user (if any), revoked old token, new token

        return new AuthResponse(access.Value, access.ExpiresAtUtc, rawRefresh);
    }

    private static string Normalize(string email) => (email ?? string.Empty).Trim().ToLowerInvariant();
}
