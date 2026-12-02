using TaskFlow.Domain;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Dtos;

public record CurrentUser(Guid Id, bool IsAdmin);

public record RegisterRequest(string Email, string Password);
public record LoginRequest(string Email, string Password);
public record RefreshRequest(string RefreshToken);
public record AuthResponse(string AccessToken, DateTime AccessTokenExpiresAtUtc, string RefreshToken);

public record CreateTaskRequest(string Title, string? Description, DateOnly? DueDate);
public record UpdateTaskRequest(string Title, string? Description, DateOnly? DueDate, TaskItemStatus Status);

public record TaskDto(Guid Id, Guid OwnerId, string Title, string? Description, DateOnly? DueDate, string Status, DateTime CreatedAtUtc)
{
    public static TaskDto From(TaskItem t) =>
        new(t.Id, t.OwnerId, t.Title, t.Description, t.DueDate, t.Status.ToString(), t.CreatedAtUtc);
}

public record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount);
