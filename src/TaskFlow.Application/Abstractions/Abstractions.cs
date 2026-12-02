using TaskFlow.Application.Dtos;
using TaskFlow.Domain;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Abstractions;

public interface IUserRepository
{
    Task AddAsync(User user, CancellationToken ct = default);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<User?> GetByEmailAsync(string email, CancellationToken ct = default);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct = default);
}

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken token, CancellationToken ct = default);
    Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default);
}

public interface ITaskRepository
{
    Task AddAsync(TaskItem task, CancellationToken ct = default);
    Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct = default);
    void Remove(TaskItem task);
    /// <param name="ownerId">When set, only this owner's tasks are returned.</param>
    Task<PagedResult<TaskItem>> ListAsync(Guid? ownerId, TaskItemStatus? status, int page, int pageSize, CancellationToken ct = default);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken ct = default);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public record AccessToken(string Value, DateTime ExpiresAtUtc);

public interface ITokenService
{
    TimeSpan RefreshTokenLifetime { get; }
    AccessToken CreateAccessToken(User user);
    string GenerateRefreshToken();
    string HashToken(string token);
}

public interface IClock
{
    DateTime UtcNow { get; }
}
