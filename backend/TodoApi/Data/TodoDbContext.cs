using Microsoft.EntityFrameworkCore;
using TodoApi.Models;

namespace TodoApi.Data;

public class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    public DbSet<TodoItem> Todos => Set<TodoItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<TodoItem>(todo =>
        {
            todo.Property(t => t.Title).IsRequired().HasMaxLength(200);
            todo.Property(t => t.Description).HasMaxLength(2000);

            // Status is stored as a string: human-readable rows, and it is only ever
            // filtered by equality. Priority deliberately stays numeric (EF default)
            // because it participates in ORDER BY — "High" < "Low" alphabetically.
            todo.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

            // The list endpoint filters/sorts on these columns.
            todo.HasIndex(t => t.Status);
            todo.HasIndex(t => t.DueDate);
            todo.HasIndex(t => t.Priority);
            todo.HasIndex(t => t.CreatedAt);
        });
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        StampAuditFields();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        StampAuditFields();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void StampAuditFields()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<TodoItem>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.UpdatedAt = now;
                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }
    }
}
