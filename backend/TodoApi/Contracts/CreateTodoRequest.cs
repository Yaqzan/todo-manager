using System.ComponentModel.DataAnnotations;
using TodoApi.Models;

namespace TodoApi.Contracts;

/// <summary>
/// Validation attributes are enforced automatically by [ApiController]: invalid
/// requests short-circuit to a 400 ValidationProblemDetails before reaching the
/// action. For positional records they must target the constructor parameter
/// (no [property:] prefix) — MVC throws at runtime otherwise.
/// </summary>
public record CreateTodoRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Description = null,
    TodoStatus Status = TodoStatus.Pending,
    TodoPriority Priority = TodoPriority.Medium,
    DateOnly? DueDate = null);
