using Microsoft.EntityFrameworkCore;
using WpfApp2.Models;

namespace WpfApp2.Data;

/// <summary>
/// PostgreSQL context and relational mapping for projects, tasks, and subtasks.
/// </summary>
public sealed class TodoDbContext(DbContextOptions<TodoDbContext> options) : DbContext(options)
{
    public DbSet<ProjectModel> Projects => Set<ProjectModel>();
    public DbSet<TaskModel> Tasks => Set<TaskModel>();
    public DbSet<SubTaskModel> SubTasks => Set<SubTaskModel>();
    public DbSet<AppMetadata> Metadata => Set<AppMetadata>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AppMetadata>(entity =>
        {
            entity.ToTable("app_metadata");
            entity.HasKey(item => item.Key);
            entity.Property(item => item.Key).HasMaxLength(100);
            entity.Property(item => item.Value).IsRequired();
        });

        modelBuilder.Entity<ProjectModel>(entity =>
        {
            entity.ToTable("projects");
            entity.HasKey(project => project.Id);
            entity.Property(project => project.Name).HasMaxLength(200).IsRequired();
            entity.Property(project => project.Color).HasMaxLength(40).IsRequired();
        });

        modelBuilder.Entity<TaskModel>(entity =>
        {
            entity.ToTable("tasks");
            entity.HasKey(task => task.Id);
            entity.Property(task => task.Title).HasMaxLength(300).IsRequired();
            entity.Property(task => task.Description).HasMaxLength(4000);
            entity.Property(task => task.Deadline).HasColumnType("timestamp without time zone");
            entity.Property(task => task.Priority).HasConversion<string>().HasMaxLength(20);
            entity.Property(task => task.Status).HasConversion<string>().HasMaxLength(20);
            entity.HasIndex(task => task.ProjectId);
            entity.HasOne<ProjectModel>()
                .WithMany()
                .HasForeignKey(task => task.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SubTaskModel>(entity =>
        {
            entity.ToTable("subtasks");
            entity.HasKey(subTask => subTask.Id);
            entity.Property(subTask => subTask.Name).HasMaxLength(300).IsRequired();
            entity.HasIndex(subTask => subTask.TaskId);
            entity.HasOne<TaskModel>()
                .WithMany(task => task.SubTasks)
                .HasForeignKey(subTask => subTask.TaskId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
