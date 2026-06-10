namespace TodoApi.Models;

/// <summary>
/// A to-do item. This is the EF Core entity — it never crosses the API boundary;
/// the request/response shapes live in Contracts/.
/// </summary>
public class TodoItem
{
    public Guid Id { get; set; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public TodoStatus Status { get; set; } = TodoStatus.Pending;

    public TodoPriority Priority { get; set; } = TodoPriority.Medium;

    /// <summary>A calendar date, not an instant — due dates have no time-of-day or timezone semantics.</summary>
    public DateOnly? DueDate { get; set; }

    /// <summary>Set when Status transitions into Completed; cleared when it leaves. See TodoService.</summary>
    public DateTime? CompletedAt { get; set; }

    // CreatedAt/UpdatedAt are stamped centrally in TodoDbContext.SaveChanges, never by callers.
    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }
}
