using TaskFlow.Application.Abstractions;
using TaskFlow.Application.Dtos;
using TaskFlow.Domain;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Tests;

public class FakeStore : IUserRepository, IRefreshTokenRepository, ITaskRepository, IUnitOfWork
{
    public List<User> Users { get; } = new();
    public List<RefreshToken> RefreshTokens { get; } = new();
    public List<TaskItem> Tasks { get; } = new();

    Task IUserRepository.AddAsync(User user, CancellationToken ct) { Users.Add(user); return Task.CompletedTask; }
    Task<User?> IUserRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Users.FirstOrDefault(u => u.Id == id));
    Task<User?> IUserRepository.GetByEmailAsync(string email, CancellationToken ct) => Task.FromResult(Users.FirstOrDefault(u => u.Email == email));
    Task<bool> IUserRepository.EmailExistsAsync(string email, CancellationToken ct) => Task.FromResult(Users.Any(u => u.Email == email));

    Task IRefreshTokenRepository.AddAsync(RefreshToken token, CancellationToken ct) { RefreshTokens.Add(token); return Task.CompletedTask; }
    Task<RefreshToken?> IRefreshTokenRepository.GetByHashAsync(string tokenHash, CancellationToken ct) =>
        Task.FromResult(RefreshTokens.FirstOrDefault(t => t.TokenHash == tokenHash));

    Task ITaskRepository.AddAsync(TaskItem task, CancellationToken ct) { Tasks.Add(task); return Task.CompletedTask; }
    Task<TaskItem?> ITaskRepository.GetByIdAsync(Guid id, CancellationToken ct) => Task.FromResult(Tasks.FirstOrDefault(t => t.Id == id));
    void ITaskRepository.Remove(TaskItem task) => Tasks.Remove(task);
    Task<PagedResult<TaskItem>> ITaskRepository.ListAsync(Guid? ownerId, TaskItemStatus? status, int page, int pageSize, CancellationToken ct)
    {
        var query = Tasks.AsEnumerable();
        if (ownerId is not null) query = query.Where(t => t.OwnerId == ownerId);
        if (status is not null) query = query.Where(t => t.Status == status);
        var all = query.OrderByDescending(t => t.CreatedAtUtc).ThenBy(t => t.Id).ToList();
        var items = all.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        return Task.FromResult(new PagedResult<TaskItem>(items, page, pageSize, all.Count));
    }

    public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;
}

public class FakeHasher : IPasswordHasher
{
    public string Hash(string password) => "hashed:" + password;
    public bool Verify(string password, string passwordHash) => passwordHash == "hashed:" + password;
}

public class FakeTokenService : ITokenService
{
    private int _counter;
    public TimeSpan RefreshTokenLifetime => TimeSpan.FromDays(7);
    public AccessToken CreateAccessToken(User user) => new($"access-{user.Id}", DateTime.UtcNow.AddMinutes(15));
    public string GenerateRefreshToken() => $"refresh-{++_counter}";
    public string HashToken(string token) => "hash:" + token;
}

public class FakeClock : IClock
{
    public DateTime UtcNow { get; set; } = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);
}
