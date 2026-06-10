using System.ComponentModel.DataAnnotations;
using TodoApi.Models;

namespace TodoApi.Contracts;

/// <summary>Full-replacement PUT semantics: every field is supplied, omitted optionals become null.</summary>
public record UpdateTodoRequest(
    [Required, MaxLength(200)] string Title,
    [MaxLength(2000)] string? Description,
    TodoStatus Status,
    TodoPriority Priority,
    DateOnly? DueDate);
