namespace TaskFlow.Domain.Entities;

public class TaskItem
{
    private TaskItem() { } // EF Core

    public TaskItem(Guid ownerId, string title, string? description, DateOnly? dueDate, DateTime createdAtUtc)
    {
        Id = Guid.NewGuid();
        OwnerId = ownerId;
        CreatedAtUtc = createdAtUtc;
        Status = TaskItemStatus.Todo;
        Apply(title, description, dueDate);
    }

    public Guid Id { get; private set; }
    public Guid OwnerId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public TaskItemStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public void Update(string title, string? description, DateOnly? dueDate, TaskItemStatus status)
    {
        Apply(title, description, dueDate);
        Status = status;
    }

    private void Apply(string title, string? description, DateOnly? dueDate)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new DomainException("Title is required.");
        if (title.Trim().Length > 200) throw new DomainException("Title must be at most 200 characters.");
        if (description is { Length: > 2000 }) throw new DomainException("Description must be at most 2000 characters.");

        Title = title.Trim();
        Description = description?.Trim();
        DueDate = dueDate;
    }
}
