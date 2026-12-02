using Microsoft.EntityFrameworkCore;
using TaskFlow.Application.Abstractions;
using TaskFlow.Application.Dtos;
using TaskFlow.Domain;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Infrastructure.Persistence;

public class UserRepository(AppDbContext db) : IUserRepository
{
    public async Task AddAsync(User user, CancellationToken ct = default) => await db.Users.AddAsync(user, ct);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default) =>
        db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct = default) =>
        db.Users.AnyAsync(u => u.Email == email, ct);
}

public class RefreshTokenRepository(AppDbContext db) : IRefreshTokenRepository
{
    public async Task AddAsync(RefreshToken token, CancellationToken ct = default) => await db.RefreshTokens.AddAsync(token, ct);

    public Task<RefreshToken?> GetByHashAsync(string tokenHash, CancellationToken ct = default) =>
        db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == tokenHash, ct);
}

public class TaskRepository(AppDbContext db) : ITaskRepository
{
    public async Task AddAsync(TaskItem task, CancellationToken ct = default) => await db.TaskItems.AddAsync(task, ct);

    public Task<TaskItem?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        db.TaskItems.FirstOrDefaultAsync(t => t.Id == id, ct);

    public void Remove(TaskItem task) => db.TaskItems.Remove(task);

    public async Task<PagedResult<TaskItem>> ListAsync(Guid? ownerId, TaskItemStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        IQueryable<TaskItem> query = db.TaskItems.AsNoTracking();
        if (ownerId is not null) query = query.Where(t => t.OwnerId == ownerId);
        if (status is not null) query = query.Where(t => t.Status == status);

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(t => t.CreatedAtUtc).ThenBy(t => t.Id)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<TaskItem>(items, page, pageSize, total);
    }
}
