using TodoApi.Models;

namespace TodoApi.Contracts;

public enum TodoSortField
{
    CreatedAt,
    DueDate,
    Priority,
    Title,
}

public enum SortDirection
{
    Asc,
    Desc,
}

/// <summary>List query options, constructed by the controller from query-string parameters.</summary>
public record TodoListQuery(
    TodoStatus? Status,
    string? Search,
    TodoSortField SortBy = TodoSortField.CreatedAt,
    SortDirection SortDir = SortDirection.Desc,
    int Page = 1,
    int PageSize = 20);
