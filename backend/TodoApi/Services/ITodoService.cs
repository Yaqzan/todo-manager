using TodoApi.Contracts;

namespace TodoApi.Services;

/// <summary>
/// Business operations for to-dos. Controllers stay thin (HTTP translation only);
/// rules like CompletedAt stamping live here, where they are unit-testable.
/// </summary>
public interface ITodoService
{
    Task<PagedResult<TodoResponse>> GetPageAsync(TodoListQuery query, CancellationToken ct = default);

    Task<TodoResponse?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<TodoResponse> CreateAsync(CreateTodoRequest request, CancellationToken ct = default);

    /// <returns>The updated to-do, or null when no to-do with <paramref name="id"/> exists.</returns>
    Task<TodoResponse?> UpdateAsync(Guid id, UpdateTodoRequest request, CancellationToken ct = default);

    /// <returns>False when no to-do with <paramref name="id"/> exists.</returns>
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
