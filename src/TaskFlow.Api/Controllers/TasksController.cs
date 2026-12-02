using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaskFlow.Application.Dtos;
using TaskFlow.Application.Services;
using TaskFlow.Domain;

namespace TaskFlow.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tasks")]
public class TasksController(TaskService tasks) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<TaskDto>> Create(CreateTaskRequest request, CancellationToken ct)
    {
        var task = await tasks.CreateAsync(User.ToCurrentUser(), request, ct);
        return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TaskDto>> Get(Guid id, CancellationToken ct) =>
        await tasks.GetAsync(User.ToCurrentUser(), id, ct);

    /// <summary>Your tasks (admins see all tasks). Supports status filter and paging.</summary>
    [HttpGet]
    public async Task<ActionResult<PagedResult<TaskDto>>> List(
        [FromQuery] TaskItemStatus? status, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        await tasks.ListAsync(User.ToCurrentUser(), status, page, pageSize, ct);

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<TaskDto>> Update(Guid id, UpdateTaskRequest request, CancellationToken ct) =>
        await tasks.UpdateAsync(User.ToCurrentUser(), id, request, ct);

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await tasks.DeleteAsync(User.ToCurrentUser(), id, ct);
        return NoContent();
    }
}
