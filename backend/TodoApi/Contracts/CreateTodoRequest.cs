using System.ComponentModel.DataAnnotations;
using TodoApi.Models;

namespace TodoApi.Contracts;

/// <summary>
/// Validation attributes are enforced automatically by [ApiController]: invalid
/// requests short-circuit to a 400 ValidationProblemDetails before reaching the action.
/// </summary>
public record CreateTodoRequest(
    [property: Required, MaxLength(200)] string Title,
    [property: MaxLength(2000)] string? Description = null,
    TodoStatus Status = TodoStatus.Pending,
    TodoPriority Priority = TodoPriority.Medium,
    DateOnly? DueDate = null);
