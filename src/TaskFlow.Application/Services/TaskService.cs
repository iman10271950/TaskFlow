using TaskFlow.Application.Abstractions;
using TaskFlow.Application.Dtos;
using TaskFlow.Domain;
using TaskFlow.Domain.Entities;

namespace TaskFlow.Application.Services;

public class TaskService(ITaskRepository tasks, IClock clock, IUnitOfWork uow)
{
    public async Task<TaskDto> CreateAsync(CurrentUser user, CreateTaskRequest request, CancellationToken ct = default)
    {
        var task = new TaskItem(user.Id, request.Title, request.Description, request.DueDate, clock.UtcNow);
        await tasks.AddAsync(task, ct);
        await uow.SaveChangesAsync(ct);
        return TaskDto.From(task);
    }

    public async Task<TaskDto> GetAsync(CurrentUser user, Guid id, CancellationToken ct = default) =>
        TaskDto.From(await LoadAsync(user, id, ct));

    public async Task<PagedResult<TaskDto>> ListAsync(CurrentUser user, TaskItemStatus? status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        // Admins see everything; regular users only their own tasks.
        var result = await tasks.ListAsync(user.IsAdmin ? null : user.Id, status, page, pageSize, ct);
        return new PagedResult<TaskDto>(result.Items.Select(TaskDto.From).ToList(), result.Page, result.PageSize, result.TotalCount);
    }

    public async Task<TaskDto> UpdateAsync(CurrentUser user, Guid id, UpdateTaskRequest request, CancellationToken ct = default)
    {
        var task = await LoadAsync(user, id, ct);
        task.Update(request.Title, request.Description, request.DueDate, request.Status);
        await uow.SaveChangesAsync(ct);
        return TaskDto.From(task);
    }

    public async Task DeleteAsync(CurrentUser user, Guid id, CancellationToken ct = default)
    {
        var task = await LoadAsync(user, id, ct);
        tasks.Remove(task);
        await uow.SaveChangesAsync(ct);
    }

    // Someone else's task is reported as "not found" so its existence is not leaked.
    private async Task<TaskItem> LoadAsync(CurrentUser user, Guid id, CancellationToken ct)
    {
        var task = await tasks.GetByIdAsync(id, ct);
        if (task is null || (!user.IsAdmin && task.OwnerId != user.Id))
            throw new NotFoundException($"Task {id} not found.");
        return task;
    }
}
