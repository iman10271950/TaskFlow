using TaskFlow.Application;
using TaskFlow.Application.Dtos;
using TaskFlow.Application.Services;
using TaskFlow.Domain;

namespace TaskFlow.Tests;

public class AuthServiceTests
{
    private static (AuthService service, FakeStore store, FakeClock clock) Arrange()
    {
        var store = new FakeStore();
        var clock = new FakeClock();
        var service = new AuthService(store, store, new FakeHasher(), new FakeTokenService(), clock, store);
        return (service, store, clock);
    }

    [Fact]
    public async Task Register_returns_tokens_and_never_stores_plain_password()
    {
        var (service, store, _) = Arrange();
        var response = await service.RegisterAsync(new RegisterRequest("Ali@Example.com", "secret123"));

        Assert.False(string.IsNullOrEmpty(response.AccessToken));
        Assert.False(string.IsNullOrEmpty(response.RefreshToken));
        var user = Assert.Single(store.Users);
        Assert.Equal("ali@example.com", user.Email);
        Assert.NotEqual("secret123", user.PasswordHash);
        Assert.Equal(UserRole.User, user.Role);
    }

    [Fact]
    public async Task Register_stores_only_a_hash_of_the_refresh_token()
    {
        var (service, store, _) = Arrange();
        var response = await service.RegisterAsync(new RegisterRequest("ali@example.com", "secret123"));
        var stored = Assert.Single(store.RefreshTokens);
        Assert.NotEqual(response.RefreshToken, stored.TokenHash);
    }

    [Fact]
    public async Task Register_rejects_duplicate_email_ignoring_case()
    {
        var (service, _, _) = Arrange();
        await service.RegisterAsync(new RegisterRequest("ali@example.com", "secret123"));
        await Assert.ThrowsAsync<ConflictException>(() =>
            service.RegisterAsync(new RegisterRequest("ALI@example.com", "another123")));
    }

    [Fact]
    public async Task Register_rejects_short_password()
    {
        var (service, _, _) = Arrange();
        await Assert.ThrowsAsync<DomainException>(() =>
            service.RegisterAsync(new RegisterRequest("ali@example.com", "short")));
    }

    [Fact]
    public async Task Login_succeeds_with_correct_credentials()
    {
        var (service, _, _) = Arrange();
        await service.RegisterAsync(new RegisterRequest("ali@example.com", "secret123"));
        var response = await service.LoginAsync(new LoginRequest("ali@example.com", "secret123"));
        Assert.False(string.IsNullOrEmpty(response.AccessToken));
    }

    [Fact]
    public async Task Login_fails_with_wrong_password()
    {
        var (service, _, _) = Arrange();
        await service.RegisterAsync(new RegisterRequest("ali@example.com", "secret123"));
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginRequest("ali@example.com", "wrong-password")));
    }

    [Fact]
    public async Task Login_fails_for_unknown_email()
    {
        var (service, _, _) = Arrange();
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.LoginAsync(new LoginRequest("nobody@example.com", "secret123")));
    }

    [Fact]
    public async Task Refresh_rotates_the_token_and_old_one_stops_working()
    {
        var (service, _, _) = Arrange();
        var first = await service.RegisterAsync(new RegisterRequest("ali@example.com", "secret123"));

        var second = await service.RefreshAsync(new RefreshRequest(first.RefreshToken));
        Assert.NotEqual(first.RefreshToken, second.RefreshToken);

        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.RefreshAsync(new RefreshRequest(first.RefreshToken)));
    }

    [Fact]
    public async Task Refresh_rejects_expired_token()
    {
        var (service, _, clock) = Arrange();
        var response = await service.RegisterAsync(new RegisterRequest("ali@example.com", "secret123"));
        clock.UtcNow = clock.UtcNow.AddDays(8);
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.RefreshAsync(new RefreshRequest(response.RefreshToken)));
    }

    [Fact]
    public async Task Refresh_rejects_unknown_token()
    {
        var (service, _, _) = Arrange();
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.RefreshAsync(new RefreshRequest("not-a-real-token")));
    }

    [Fact]
    public async Task Logout_revokes_the_refresh_token()
    {
        var (service, _, _) = Arrange();
        var response = await service.RegisterAsync(new RegisterRequest("ali@example.com", "secret123"));
        await service.LogoutAsync(new RefreshRequest(response.RefreshToken));
        await Assert.ThrowsAsync<UnauthorizedException>(() =>
            service.RefreshAsync(new RefreshRequest(response.RefreshToken)));
    }

    [Fact]
    public async Task EnsureAdmin_creates_admin_once()
    {
        var (service, store, _) = Arrange();
        await service.EnsureAdminAsync("admin@example.com", "admin-pass-123");
        await service.EnsureAdminAsync("admin@example.com", "admin-pass-123");
        var admin = Assert.Single(store.Users);
        Assert.Equal(UserRole.Admin, admin.Role);
    }
}
