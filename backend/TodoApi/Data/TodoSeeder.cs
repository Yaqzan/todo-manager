using Microsoft.EntityFrameworkCore;
using TodoApi.Models;

namespace TodoApi.Data;

/// <summary>Development-only sample data so the app demonstrates well on first run.</summary>
public static class TodoSeeder
{
    public static async Task SeedAsync(TodoDbContext db)
    {
        if (await db.Todos.AnyAsync())
        {
            return;
        }

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        db.Todos.AddRange(
            new TodoItem
            {
                Id = Guid.CreateVersion7(),
                Title = "Review pull request #42",
                Description = "Focus on the pagination logic and error handling paths.",
                Status = TodoStatus.Pending,
                Priority = TodoPriority.High,
                DueDate = today,
            },
            new TodoItem
            {
                Id = Guid.CreateVersion7(),
                Title = "Fix flaky checkout integration test",
                Description = "Fails intermittently on CI — suspect a shared fixture mutating state.",
                Status = TodoStatus.InProgress,
                Priority = TodoPriority.High,
                DueDate = today.AddDays(-2),
            },
            new TodoItem
            {
                Id = Guid.CreateVersion7(),
                Title = "Write deployment runbook",
                Description = "Cover rollback, secrets rotation, and the migration step.",
                Status = TodoStatus.InProgress,
                Priority = TodoPriority.Medium,
                DueDate = today.AddDays(3),
            },
            new TodoItem
            {
                Id = Guid.CreateVersion7(),
                Title = "Upgrade EF Core to the latest patch",
                Status = TodoStatus.Pending,
                Priority = TodoPriority.Low,
            },
            new TodoItem
            {
                Id = Guid.CreateVersion7(),
                Title = "Set up staging environment",
                Description = "Mirror production config; seed with anonymised data.",
                Status = TodoStatus.Completed,
                Priority = TodoPriority.Medium,
                CompletedAt = DateTime.UtcNow.AddDays(-1),
            },
            new TodoItem
            {
                Id = Guid.CreateVersion7(),
                Title = "Draft Q3 roadmap",
                Status = TodoStatus.Pending,
                Priority = TodoPriority.Low,
                DueDate = today.AddDays(14),
            });

        await db.SaveChangesAsync();
    }
}
