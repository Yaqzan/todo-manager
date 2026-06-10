using Microsoft.EntityFrameworkCore;
using TodoApi.Contracts;
using TodoApi.Data;
using TodoApi.Models;

namespace TodoApi.Services;

public class TodoService(TodoDbContext db) : ITodoService
{
    public async Task<PagedResult<TodoResponse>> GetPageAsync(TodoListQuery query, CancellationToken ct = default)
    {
        // IQueryable composes lazily: nothing executes until CountAsync/ToListAsync,
        // and EF translates each terminal call into a single SQL statement.
        var todos = db.Todos.AsNoTracking();

        if (query.Status is { } status)
        {
            todos = todos.Where(t => t.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(query.Search))
        {
            // ToLower() keeps matching case-insensitive beyond ASCII (SQLite LIKE is
            // ASCII-only case-insensitive). Not index-friendly — acceptable at this
            // scale; full-text search is the production answer (see README).
            var term = query.Search.Trim().ToLower();
            todos = todos.Where(t =>
                t.Title.ToLower().Contains(term) ||
                (t.Description != null && t.Description.ToLower().Contains(term)));
        }

        todos = ApplySort(todos, query.SortBy, query.SortDir);

        var totalCount = await todos.CountAsync(ct);
        var items = await todos
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync(ct);

        return new PagedResult<TodoResponse>(
            items.Select(t => t.ToResponse()).ToList(),
            query.Page,
            query.PageSize,
            totalCount);
    }

    public async Task<TodoResponse?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var todo = await db.Todos.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
        return todo?.ToResponse();
    }

    public async Task<TodoResponse> CreateAsync(CreateTodoRequest request, CancellationToken ct = default)
    {
        var todo = new TodoItem
        {
            // Version 7 GUIDs are time-ordered: inserts stay append-friendly and ids
            // don't reveal row counts the way sequential integers do.
            Id = Guid.CreateVersion7(),
            Title = request.Title.Trim(),
            Description = Normalize(request.Description),
            Status = request.Status,
            Priority = request.Priority,
            DueDate = request.DueDate,
            CompletedAt = request.Status == TodoStatus.Completed ? DateTime.UtcNow : null,
        };

        db.Todos.Add(todo);
        await db.SaveChangesAsync(ct);

        return todo.ToResponse();
    }

    public async Task<TodoResponse?> UpdateAsync(Guid id, UpdateTodoRequest request, CancellationToken ct = default)
    {
        var todo = await db.Todos.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (todo is null)
        {
            return null;
        }

        // CompletedAt records the transition into Completed, not every save while completed.
        if (request.Status == TodoStatus.Completed && todo.Status != TodoStatus.Completed)
        {
            todo.CompletedAt = DateTime.UtcNow;
        }
        else if (request.Status != TodoStatus.Completed)
        {
            todo.CompletedAt = null;
        }

        todo.Title = request.Title.Trim();
        todo.Description = Normalize(request.Description);
        todo.Status = request.Status;
        todo.Priority = request.Priority;
        todo.DueDate = request.DueDate;

        // The change tracker diffs against original values, so an identical PUT
        // issues no UPDATE and UpdatedAt is left untouched.
        await db.SaveChangesAsync(ct);

        return todo.ToResponse();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        // ExecuteDelete issues a single DELETE without loading the entity first.
        var deleted = await db.Todos.Where(t => t.Id == id).ExecuteDeleteAsync(ct);
        return deleted > 0;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static IQueryable<TodoItem> ApplySort(IQueryable<TodoItem> todos, TodoSortField sortBy, SortDirection dir)
    {
        var asc = dir == SortDirection.Asc;
        return sortBy switch
        {
            // Items without a due date always sort last — they're the least urgent view.
            TodoSortField.DueDate => asc
                ? todos.OrderBy(t => t.DueDate == null).ThenBy(t => t.DueDate)
                : todos.OrderBy(t => t.DueDate == null).ThenByDescending(t => t.DueDate),
            TodoSortField.Priority => asc
                ? todos.OrderBy(t => t.Priority).ThenByDescending(t => t.CreatedAt)
                : todos.OrderByDescending(t => t.Priority).ThenByDescending(t => t.CreatedAt),
            TodoSortField.Title => asc
                ? todos.OrderBy(t => t.Title)
                : todos.OrderByDescending(t => t.Title),
            _ => asc
                ? todos.OrderBy(t => t.CreatedAt)
                : todos.OrderByDescending(t => t.CreatedAt),
        };
    }
}
