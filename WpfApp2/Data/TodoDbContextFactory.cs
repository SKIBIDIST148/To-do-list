using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace WpfApp2.Data;

/// <summary>Creates the PostgreSQL context for EF Core design-time commands.</summary>
public sealed class TodoDbContextFactory : IDesignTimeDbContextFactory<TodoDbContext>
{
    /// <inheritdoc />
    public TodoDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("TODO_DB_CONNECTION")
            ?? "Host=localhost;Port=5432;Database=todo_app;Username=postgres;Password=postgres";
        var options = new DbContextOptionsBuilder<TodoDbContext>()
            .UseNpgsql(connectionString)
            .Options;
        return new TodoDbContext(options);
    }
}
