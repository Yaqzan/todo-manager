using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using TodoApi.Contracts;
using TodoApi.Data;
using TodoApi.Models;
using TodoApi.Services;

namespace TodoApi.Tests.Unit;

/// <summary>
/// Service tests run against in-memory SQLite (a real relational engine, so LINQ
/// translation is exercised) rather than the EF InMemory provider, which skips
/// SQL translation entirely and can green-light untranslatable queries.
/// </summary>
public sealed class TodoServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly TodoDbContext _db;
    private readonly TodoService _service;

    public TodoServiceTests()
    {
        // A ":memory:" database lives exactly as long as this open connection.
        _connection = new SqliteConnection("Data Source=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<TodoDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new TodoDbContext(options);
        _db.Database.EnsureCreated();
        _service = new TodoService(_db);
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }

    // ------------------------------------------------------------------ Create

    [Fact]
    public async Task CreateAsync_AppliesDefaults_AndAuditStamps()
    {
        var created = await _service.CreateAsync(new CreateTodoRequest("Write tests"));

        Assert.NotEqual(Guid.Empty, created.Id);
        Assert.Equal(TodoStatus.Pending, created.Status);
        Assert.Equal(TodoPriority.Medium, created.Priority);
        Assert.Null(created.CompletedAt);
        Assert.NotEqual(default, created.CreatedAt);
        Assert.Equal(created.CreatedAt, created.UpdatedAt);

        var persisted = await _service.GetByIdAsync(created.Id);
        Assert.NotNull(persisted);
        Assert.Equal("Write tests", persisted.Title);
    }

    [Fact]
    public async Task CreateAsync_WhenCreatedAsCompleted_StampsCompletedAt()
    {
        var created = await _service.CreateAsync(new CreateTodoRequest("Done already", Status: TodoStatus.Completed));

        Assert.NotNull(created.CompletedAt);
    }

    [Fact]
    public async Task CreateAsync_TrimsTitle_AndNormalizesBlankDescriptionToNull()
    {
        var created = await _service.CreateAsync(new CreateTodoRequest("  padded title  ", "   "));

        Assert.Equal("padded title", created.Title);
        Assert.Null(created.Description);
    }

    // ------------------------------------------------------------------ Read

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenMissing()
    {
        Assert.Null(await _service.GetByIdAsync(Guid.NewGuid()));
    }

    // ------------------------------------------------------------------ Update

    [Fact]
    public async Task UpdateAsync_TransitionIntoCompleted_SetsCompletedAt()
    {
        var created = await _service.CreateAsync(new CreateTodoRequest("Ship it"));

        var updated = await _service.UpdateAsync(created.Id, new UpdateTodoRequest(
            "Ship it", null, TodoStatus.Completed, TodoPriority.Medium, null));

        Assert.NotNull(updated);
        Assert.NotNull(updated.CompletedAt);
    }

    [Fact]
    public async Task UpdateAsync_TransitionOutOfCompleted_ClearsCompletedAt()
    {
        var created = await _service.CreateAsync(new CreateTodoRequest("Reopen me", Status: TodoStatus.Completed));

        var updated = await _service.UpdateAsync(created.Id, new UpdateTodoRequest(
            "Reopen me", null, TodoStatus.Pending, TodoPriority.Medium, null));

        Assert.NotNull(updated);
        Assert.Null(updated.CompletedAt);
    }

    [Fact]
    public async Task UpdateAsync_WhileStayingCompleted_KeepsOriginalCompletedAt()
    {
        var created = await _service.CreateAsync(new CreateTodoRequest("Stay done", Status: TodoStatus.Completed));
        var originalCompletedAt = created.CompletedAt;

        var updated = await _service.UpdateAsync(created.Id, new UpdateTodoRequest(
            "Stay done (renamed)", null, TodoStatus.Completed, TodoPriority.High, null));

        Assert.NotNull(updated);
        Assert.Equal(originalCompletedAt, updated.CompletedAt);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenMissing()
    {
        var result = await _service.UpdateAsync(Guid.NewGuid(), new UpdateTodoRequest(
            "Ghost", null, TodoStatus.Pending, TodoPriority.Low, null));

        Assert.Null(result);
    }

    // ------------------------------------------------------------------ Delete

    [Fact]
    public async Task DeleteAsync_RemovesTodo()
    {
        var created = await _service.CreateAsync(new CreateTodoRequest("Delete me"));

        Assert.True(await _service.DeleteAsync(created.Id));
        Assert.Null(await _service.GetByIdAsync(created.Id));
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenMissing()
    {
        Assert.False(await _service.DeleteAsync(Guid.NewGuid()));
    }

    // ------------------------------------------------------------------ List

    [Fact]
    public async Task GetPageAsync_FiltersByStatus()
    {
        await _service.CreateAsync(new CreateTodoRequest("a", Status: TodoStatus.Pending));
        await _service.CreateAsync(new CreateTodoRequest("b", Status: TodoStatus.Completed));
        await _service.CreateAsync(new CreateTodoRequest("c", Status: TodoStatus.Pending));

        var page = await _service.GetPageAsync(new TodoListQuery(TodoStatus.Pending, null));

        Assert.Equal(2, page.TotalCount);
        Assert.All(page.Items, t => Assert.Equal(TodoStatus.Pending, t.Status));
    }

    [Fact]
    public async Task GetPageAsync_SearchesTitleAndDescription_CaseInsensitively()
    {
        await _service.CreateAsync(new CreateTodoRequest("Buy GROCERIES"));
        await _service.CreateAsync(new CreateTodoRequest("Unrelated", "remember the groceries list"));
        await _service.CreateAsync(new CreateTodoRequest("Nothing to see"));

        var page = await _service.GetPageAsync(new TodoListQuery(null, "groceries"));

        Assert.Equal(2, page.TotalCount);
    }

    [Fact]
    public async Task GetPageAsync_SortsByDueDateAscending_WithNullsLast()
    {
        var later = await _service.CreateAsync(new CreateTodoRequest("later", DueDate: new DateOnly(2026, 12, 1)));
        var none = await _service.CreateAsync(new CreateTodoRequest("no due date"));
        var soon = await _service.CreateAsync(new CreateTodoRequest("soon", DueDate: new DateOnly(2026, 6, 15)));

        var page = await _service.GetPageAsync(new TodoListQuery(null, null, TodoSortField.DueDate, SortDirection.Asc));

        Assert.Equal([soon.Id, later.Id, none.Id], page.Items.Select(t => t.Id));
    }

    [Fact]
    public async Task GetPageAsync_SortsByPriorityDescending_UrgentFirst()
    {
        // Guards the storage decision: Priority is numeric, so High > Medium > Low —
        // not alphabetical ("High" < "Low" < "Medium" would fail this test).
        await _service.CreateAsync(new CreateTodoRequest("low", Priority: TodoPriority.Low));
        await _service.CreateAsync(new CreateTodoRequest("high", Priority: TodoPriority.High));
        await _service.CreateAsync(new CreateTodoRequest("medium", Priority: TodoPriority.Medium));

        var page = await _service.GetPageAsync(new TodoListQuery(null, null, TodoSortField.Priority, SortDirection.Desc));

        Assert.Equal(
            [TodoPriority.High, TodoPriority.Medium, TodoPriority.Low],
            page.Items.Select(t => t.Priority));
    }

    [Fact]
    public async Task GetPageAsync_Paginates()
    {
        for (var i = 1; i <= 5; i++)
        {
            await _service.CreateAsync(new CreateTodoRequest($"todo {i}"));
        }

        var page = await _service.GetPageAsync(new TodoListQuery(null, null, Page: 2, PageSize: 2));

        Assert.Equal(2, page.Items.Count);
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(3, page.TotalPages);
        Assert.Equal(2, page.Page);
    }
}
