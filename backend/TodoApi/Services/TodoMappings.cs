using TodoApi.Contracts;
using TodoApi.Models;

namespace TodoApi.Services;

/// <summary>
/// Manual entity→DTO mapping. With one aggregate and nine fields, explicit code is
/// simpler and safer than a mapping library (compile-time checked, trivially debuggable).
/// </summary>
internal static class TodoMappings
{
    public static TodoResponse ToResponse(this TodoItem todo) => new(
        todo.Id,
        todo.Title,
        todo.Description,
        todo.Status,
        todo.Priority,
        todo.DueDate,
        todo.CompletedAt,
        todo.CreatedAt,
        todo.UpdatedAt);
}
