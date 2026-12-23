using Microsoft.EntityFrameworkCore;
using WpfApp2.Data;
using WpfApp2.Models;
using WpfApp2.Services;
using Xunit;

namespace WpfApp2.Tests;

/// <summary>
/// Integration tests against a real PostgreSQL database.
/// They run only when the TODO_TEST_DB_CONNECTION environment variable points to a disposable test database;
/// the database is wiped before every test.
/// </summary>
public sealed class PostgresFactAttribute : FactAttribute
{
    public PostgresFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(PostgresTodoServiceTests.ConnectionString))
            Skip = "TODO_TEST_DB_CONNECTION is not set; PostgreSQL integration tests were skipped.";
    }
}

/// <summary>PostgreSQL tests share one database, so they must not run in parallel with each other.</summary>
[CollectionDefinition("PostgreSQL", DisableParallelization = true)]
public sealed class PostgresCollection
{
}

[Collection("PostgreSQL")]
public class PostgresTodoServiceTests
{
    public static string? ConnectionString => Environment.GetEnvironmentVariable("TODO_TEST_DB_CONNECTION");

    private static DbContextOptions<TodoDbContext> Options()
    {
        var options = new DbContextOptionsBuilder<TodoDbContext>()
            .UseNpgsql(ConnectionString!)
            .Options;
        using var db = new TodoDbContext(options);
        db.Database.Migrate();
        db.SubTasks.RemoveRange(db.SubTasks);
        db.Tasks.RemoveRange(db.Tasks);
        db.Projects.RemoveRange(db.Projects);
        db.Metadata.RemoveRange(db.Metadata);
        db.SaveChanges();
        return options;
    }

    [PostgresFact]
    public void SaveThenLoad_RoundTripsProjectsTasksAndSubTasks()
    {
        var service = new PostgresTodoService(Options());
        var project = new ProjectModel { Name = "Учёба", Color = "Red" };
        var task = new TaskModel
        {
            Title = "Курсовая",
            Description = "Написать введение",
            Deadline = new DateTime(2026, 12, 31, 12, 0, 0),
            Priority = PriorityType.High,
            Status = TaskStatusType.InProgress,
            ProjectId = project.Id,
        };
        task.SubTasks.Add(new SubTaskModel { Name = "Введение", TaskId = task.Id, IsCompleted = true });

        service.Save([project], [task]);
        var (projects, tasks) = service.Load();

        var loadedProject = Assert.Single(projects);
        Assert.Equal("Учёба", loadedProject.Name);
        var loadedTask = Assert.Single(tasks);
        Assert.Equal("Курсовая", loadedTask.Title);
        Assert.Equal(PriorityType.High, loadedTask.Priority);
        Assert.Equal(TaskStatusType.InProgress, loadedTask.Status);
        Assert.Equal(new DateTime(2026, 12, 31, 12, 0, 0), loadedTask.Deadline);
        var loadedSubTask = Assert.Single(loadedTask.SubTasks);
        Assert.Equal("Введение", loadedSubTask.Name);
        Assert.True(loadedSubTask.IsCompleted);
    }

    [PostgresFact]
    public void Save_UpdatesExistingEntities_AndDeletesRemovedOnes()
    {
        var service = new PostgresTodoService(Options());
        var project = new ProjectModel { Name = "Дом", Color = "Green" };
        var task = new TaskModel { Title = "Посуда", ProjectId = project.Id };
        task.SubTasks.Add(new SubTaskModel { Name = "Помыть", TaskId = task.Id });
        service.Save([project], [task]);

        project.Name = "Быт";
        task.Title = "Помыть посуду";
        task.Status = TaskStatusType.Completed;
        task.SubTasks[0].IsCompleted = true;
        task.SubTasks.Add(new SubTaskModel { Name = "Вытереть", TaskId = task.Id });
        service.Save([project], [task]);

        var (projects, tasks) = service.Load();
        Assert.Equal("Быт", Assert.Single(projects).Name);
        var loadedTask = Assert.Single(tasks);
        Assert.Equal("Помыть посуду", loadedTask.Title);
        Assert.Equal(TaskStatusType.Completed, loadedTask.Status);
        Assert.Equal(2, loadedTask.SubTasks.Count);
        Assert.Contains(loadedTask.SubTasks, s => s.Name == "Помыть" && s.IsCompleted);

        // Remove one subtask, then everything
        task.SubTasks.Remove(task.SubTasks[0]);
        service.Save([project], [task]);
        (_, tasks) = service.Load();
        Assert.Equal("Вытереть", Assert.Single(Assert.Single(tasks).SubTasks).Name);

        service.Save([], tasks);
        (projects, tasks) = service.Load();
        Assert.Empty(projects);
        Assert.Empty(tasks);

        using var db = new TodoDbContext(Options());
        Assert.Empty(db.SubTasks.ToList());
    }

    [PostgresFact]
    public void Save_DeletingProject_CascadesToTasksAndSubTasks()
    {
        var options = Options();
        var service = new PostgresTodoService(options);
        var project = new ProjectModel { Name = "Временный", Color = "Gray" };
        var task = new TaskModel { Title = "Задача", ProjectId = project.Id };
        task.SubTasks.Add(new SubTaskModel { Name = "Подзадача", TaskId = task.Id });
        service.Save([project], [task]);

        service.Save([], []);

        using var db = new TodoDbContext(options);
        Assert.Empty(db.Projects.ToList());
        Assert.Empty(db.Tasks.ToList());
        Assert.Empty(db.SubTasks.ToList());
    }

    [PostgresFact]
    public void Save_IgnoresTasksWithoutProject()
    {
        var options = Options();
        var service = new PostgresTodoService(options);
        var orphan = new TaskModel { Title = "Сирота", ProjectId = Guid.NewGuid() };

        service.Save([], [orphan]);

        using var db = new TodoDbContext(options);
        Assert.Empty(db.Tasks.ToList());
    }

    [PostgresFact]
    public void Save_ReassignsTaskToAnotherProject()
    {
        var service = new PostgresTodoService(Options());
        var first = new ProjectModel { Name = "Первый", Color = "Red" };
        var second = new ProjectModel { Name = "Второй", Color = "Blue" };
        var task = new TaskModel { Title = "Переезд", ProjectId = first.Id };
        service.Save([first, second], [task]);

        task.ProjectId = second.Id;
        service.Save([first, second], [task]);

        var (_, tasks) = service.Load();
        Assert.Equal(second.Id, Assert.Single(tasks).ProjectId);
    }

    [PostgresFact]
    public void Load_OrdersProjectsAndTasksByNameOrTitle()
    {
        var service = new PostgresTodoService(Options());
        var projectB = new ProjectModel { Name = "Бета", Color = "Red" };
        var projectA = new ProjectModel { Name = "Альфа", Color = "Red" };
        service.Save([projectB, projectA],
        [
            new TaskModel { Title = "Яблоко", ProjectId = projectA.Id },
            new TaskModel { Title = "Арбуз", ProjectId = projectA.Id },
        ]);

        var (projects, tasks) = service.Load();

        Assert.Equal(["Альфа", "Бета"], projects.Select(p => p.Name));
        Assert.Equal(["Арбуз", "Яблоко"], tasks.Select(t => t.Title));
    }

    [PostgresFact]
    public void MainViewModel_WorksWithPostgresService()
    {
        var options = Options();
        var service = new PostgresTodoService(options);
        var vm = new ViewModels.MainViewModel(service, new FakeDialogService());

        vm.AddProjectCommand.Execute(null);
        vm.SelectedTaskProject = vm.Projects.Single();
        vm.AddTaskCommand.Execute(null);
        vm.SaveChangesCommand.Execute(null);

        var reloaded = new ViewModels.MainViewModel(new PostgresTodoService(options), new FakeDialogService());
        var project = Assert.Single(reloaded.Projects);
        Assert.Equal("Новый проект", project.Name);
        var task = Assert.Single(reloaded.Tasks);
        Assert.Equal("Новая задача", task.Title);
        Assert.Equal(project.Id, task.ProjectId);
    }
}
