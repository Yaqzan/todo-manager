using TodoApi.Models;

namespace TodoApi.Contracts;

/// <summary>
/// What the API returns for a to-do. Decoupled from the entity so storage can
/// evolve without breaking clients.
/// </summary>
public record TodoResponse(
    Guid Id,
    string Title,
    string? Description,
    TodoStatus Status,
    TodoPriority Priority,
    DateOnly? DueDate,
    DateTime? CompletedAt,
    DateTime CreatedAt,
    DateTime UpdatedAt);
