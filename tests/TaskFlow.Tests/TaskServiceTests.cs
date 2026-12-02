using TaskFlow.Application;
using TaskFlow.Application.Dtos;
using TaskFlow.Application.Services;
using TaskFlow.Domain;

namespace TaskFlow.Tests;

public class TaskServiceTests
{
    private static readonly CurrentUser Alice = new(Guid.NewGuid(), false);
    private static readonly CurrentUser Bob = new(Guid.NewGuid(), false);
    private static readonly CurrentUser Admin = new(Guid.NewGuid(), true);

    private static (TaskService service, FakeClock clock) Arrange()
    {
        var store = new FakeStore();
        var clock = new FakeClock();
        return (new TaskService(store, clock, store), clock);
    }

    [Fact]
    public async Task Create_then_get_own_task()
    {
        var (service, _) = Arrange();
        var created = await service.CreateAsync(Alice, new CreateTaskRequest("Write tests", "xunit", null));
        var fetched = await service.GetAsync(Alice, created.Id);
        Assert.Equal("Write tests", fetched.Title);
        Assert.Equal("Todo", fetched.Status);
        Assert.Equal(Alice.Id, fetched.OwnerId);
    }

    [Fact]
    public async Task Create_rejects_empty_title()
    {
        var (service, _) = Arrange();
        await Assert.ThrowsAsync<DomainException>(() =>
            service.CreateAsync(Alice, new CreateTaskRequest("   ", null, null)));
    }

    [Fact]
    public async Task User_cannot_read_someone_elses_task()
    {
        var (service, _) = Arrange();
        var task = await service.CreateAsync(Alice, new CreateTaskRequest("Private", null, null));
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(Bob, task.Id));
    }

    [Fact]
    public async Task User_cannot_update_or_delete_someone_elses_task()
    {
        var (service, _) = Arrange();
        var task = await service.CreateAsync(Alice, new CreateTaskRequest("Private", null, null));
        await Assert.ThrowsAsync<NotFoundException>(() =>
            service.UpdateAsync(Bob, task.Id, new UpdateTaskRequest("Hacked", null, null, TaskItemStatus.Done)));
        await Assert.ThrowsAsync<NotFoundException>(() => service.DeleteAsync(Bob, task.Id));
    }

    [Fact]
    public async Task Admin_can_read_any_task()
    {
        var (service, _) = Arrange();
        var task = await service.CreateAsync(Alice, new CreateTaskRequest("Alice task", null, null));
        var fetched = await service.GetAsync(Admin, task.Id);
        Assert.Equal(task.Id, fetched.Id);
    }

    [Fact]
    public async Task List_returns_only_own_tasks_for_regular_users_and_all_for_admin()
    {
        var (service, _) = Arrange();
        await service.CreateAsync(Alice, new CreateTaskRequest("A1", null, null));
        await service.CreateAsync(Alice, new CreateTaskRequest("A2", null, null));
        await service.CreateAsync(Bob, new CreateTaskRequest("B1", null, null));

        Assert.Equal(2, (await service.ListAsync(Alice, null, 1, 20)).TotalCount);
        Assert.Equal(1, (await service.ListAsync(Bob, null, 1, 20)).TotalCount);
        Assert.Equal(3, (await service.ListAsync(Admin, null, 1, 20)).TotalCount);
    }

    [Fact]
    public async Task List_paginates()
    {
        var (service, clock) = Arrange();
        for (var i = 1; i <= 5; i++)
        {
            clock.UtcNow = clock.UtcNow.AddMinutes(1);
            await service.CreateAsync(Alice, new CreateTaskRequest($"Task {i}", null, null));
        }

        var page2 = await service.ListAsync(Alice, null, page: 2, pageSize: 2);
        Assert.Equal(2, page2.Items.Count);
        Assert.Equal(5, page2.TotalCount);
        Assert.Equal(2, page2.Page);
        // newest first: page 1 = Task 5, Task 4; page 2 = Task 3, Task 2
        Assert.Equal("Task 3", page2.Items[0].Title);
    }

    [Fact]
    public async Task List_clamps_invalid_paging_values()
    {
        var (service, _) = Arrange();
        await service.CreateAsync(Alice, new CreateTaskRequest("A1", null, null));
        var result = await service.ListAsync(Alice, null, page: -3, pageSize: 100000);
        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
    }

    [Fact]
    public async Task List_filters_by_status()
    {
        var (service, _) = Arrange();
        var t1 = await service.CreateAsync(Alice, new CreateTaskRequest("A1", null, null));
        await service.CreateAsync(Alice, new CreateTaskRequest("A2", null, null));
        await service.UpdateAsync(Alice, t1.Id, new UpdateTaskRequest("A1", null, null, TaskItemStatus.Done));

        var done = await service.ListAsync(Alice, TaskItemStatus.Done, 1, 20);
        var single = Assert.Single(done.Items);
        Assert.Equal("A1", single.Title);
    }

    [Fact]
    public async Task Update_changes_fields_and_status()
    {
        var (service, _) = Arrange();
        var task = await service.CreateAsync(Alice, new CreateTaskRequest("Old", null, null));
        var updated = await service.UpdateAsync(Alice, task.Id,
            new UpdateTaskRequest("New", "details", new DateOnly(2027, 3, 1), TaskItemStatus.InProgress));
        Assert.Equal("New", updated.Title);
        Assert.Equal("InProgress", updated.Status);
        Assert.Equal(new DateOnly(2027, 3, 1), updated.DueDate);
    }

    [Fact]
    public async Task Delete_removes_the_task()
    {
        var (service, _) = Arrange();
        var task = await service.CreateAsync(Alice, new CreateTaskRequest("Temp", null, null));
        await service.DeleteAsync(Alice, task.Id);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(Alice, task.Id));
    }
}
