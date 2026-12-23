using System.IO;
using System.Collections.ObjectModel;
using System.Text.Json;
using WpfApp2.Models;
using WpfApp2.Services;
using Xunit;

namespace WpfApp2.Tests;

public class TaskModelTests
{
    [Fact]
    public void IsExpired_PastDeadlineAndNotCompleted_IsTrue()
    {
        var task = new TaskModel { Deadline = DateTime.Now.AddDays(-1), Status = TaskStatusType.InProgress };

        Assert.True(task.IsExpired);
    }

    [Theory]
    [InlineData(TaskStatusType.New)]
    [InlineData(TaskStatusType.InProgress)]
    public void IsExpired_PastDeadlineAndNotCompleted_IsTrue_ForAnyOpenStatus(TaskStatusType status)
    {
        var task = new TaskModel { Deadline = DateTime.Now.AddDays(-1), Status = status };

        Assert.True(task.IsExpired);
    }

    [Fact]
    public void IsExpired_PastDeadlineButCompleted_IsFalse()
    {
        var task = new TaskModel { Deadline = DateTime.Now.AddDays(-1), Status = TaskStatusType.Completed };

        Assert.False(task.IsExpired);
    }

    [Fact]
    public void IsExpired_FutureDeadline_IsFalse()
    {
        var task = new TaskModel { Deadline = DateTime.Now.AddDays(1), Status = TaskStatusType.New };

        Assert.False(task.IsExpired);
    }

    [Fact]
    public void NewModel_GetsUniqueIds_AndEmptySubTaskList()
    {
        var first = new TaskModel();
        var second = new TaskModel();

        Assert.NotEqual(first.Id, second.Id);
        Assert.NotEqual(Guid.Empty, first.Id);
        Assert.NotNull(first.SubTasks);
        Assert.Empty(first.SubTasks);
    }

    [Fact]
    public void SubTaskModel_HasNewIdByDefault()
    {
        var subTask = new SubTaskModel();

        Assert.NotEqual(Guid.Empty, subTask.Id);
        Assert.False(subTask.IsCompleted);
    }
}

public class JsonServiceTests
{
    [Fact]
    public void SaveThenLoad_RoundTripsProjects()
    {
        var path = Path.Combine(Path.GetTempPath(), $"todo-test-{Guid.NewGuid():N}.json");
        try
        {
            var projects = new ObservableCollection<ProjectModel>
            {
                new() { Name = "Проект", Color = "Blue" },
            };

            JsonService.Save(path, projects);
            var loaded = JsonService.Load<ObservableCollection<ProjectModel>>(path);

            Assert.NotNull(loaded);
            var project = Assert.Single(loaded!);
            Assert.Equal(projects[0].Id, project.Id);
            Assert.Equal("Проект", project.Name);
            Assert.Equal("Blue", project.Color);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Load_MissingFile_ReturnsNull()
    {
        var path = Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}.json");

        var loaded = JsonService.Load<ObservableCollection<ProjectModel>>(path);

        Assert.Null(loaded);
    }

    [Fact]
    public void Save_WritesIndentedJson()
    {
        var path = Path.Combine(Path.GetTempPath(), $"todo-test-{Guid.NewGuid():N}.json");
        try
        {
            JsonService.Save(path, new ProjectModel { Name = "A", Color = "Red" });

            var json = File.ReadAllText(path);
            Assert.Contains("\n", json);
            using var doc = JsonDocument.Parse(json);
            Assert.Equal("A", doc.RootElement.GetProperty("Name").GetString());
        }
        finally
        {
            File.Delete(path);
        }
    }
}
