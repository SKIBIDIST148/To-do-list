using System.Collections.ObjectModel;
using WpfApp2.Models;
using WpfApp2.ViewModels;
using Xunit;

namespace WpfApp2.Tests;

public class MainViewModelTests
{
    private static readonly Guid ProjectAId = Guid.NewGuid();
    private static readonly Guid ProjectBId = Guid.NewGuid();

    private readonly FakeTodoService _service = new();
    private readonly FakeDialogService _dialogs = new();

    public MainViewModelTests()
    {
        _service.Projects = new ObservableCollection<ProjectModel>
        {
            new() { Id = ProjectAId, Name = "Учёба", Color = "Red" },
            new() { Id = ProjectBId, Name = "Дом", Color = "Green" },
        };
        _service.Tasks = new ObservableCollection<TaskModel>
        {
            new() { Title = "Курсовая", Description = "Написать", ProjectId = ProjectAId, Priority = PriorityType.High, Status = TaskStatusType.InProgress, Deadline = DateTime.Now.AddDays(5) },
            new() { Title = "Лабораторная", Description = "Сдать", ProjectId = ProjectAId, Priority = PriorityType.Low, Status = TaskStatusType.New, Deadline = DateTime.Now.AddDays(-5) },
            new() { Title = "Помыть посуду", Description = "Кухня", ProjectId = ProjectBId, Priority = PriorityType.Medium, Status = TaskStatusType.Completed, Deadline = DateTime.Now.AddDays(1) },
        };
    }

    private MainViewModel CreateViewModel() => new(_service, _dialogs);

    // ===== Загрузка =====

    [Fact]
    public void Constructor_LoadsProjectsAndTasks_AndFillsFilteredCollections()
    {
        var vm = CreateViewModel();

        Assert.Equal(1, _service.LoadCount);
        Assert.Equal(2, vm.Projects.Count);
        Assert.Equal(3, vm.Tasks.Count);
        Assert.Equal(2, vm.FilteredProjects.Count);
        Assert.Equal(3, vm.FilteredTasks.Count);
    }

    // ===== Проекты =====

    [Fact]
    public void AddProject_AddsDefaultProject_AndShowsItInFilteredList()
    {
        var vm = CreateViewModel();

        vm.AddProjectCommand.Execute(null);

        Assert.Equal(3, vm.Projects.Count);
        Assert.Equal(3, vm.FilteredProjects.Count);
        var added = vm.Projects.Last();
        Assert.Equal("Новый проект", added.Name);
        Assert.Equal("White", added.Color);
        Assert.False(string.IsNullOrWhiteSpace(added.Id.ToString()));
    }

    [Fact]
    public void ProjectSearchText_FiltersProjectsByName_CaseInsensitive()
    {
        var vm = CreateViewModel();

        vm.ProjectSearchText = "УЧЁ";

        var project = Assert.Single(vm.FilteredProjects);
        Assert.Equal("Учёба", project.Name);
    }

    [Fact]
    public void DeleteProject_WhenConfirmed_RemovesProject()
    {
        var vm = CreateViewModel();
        vm.SelectedProject = vm.Projects[0];

        vm.DeleteProjectCommand.Execute(null);

        Assert.Single(_dialogs.Confirmations);
        Assert.Single(vm.Projects);
        Assert.Equal("Дом", vm.Projects[0].Name);
        Assert.Single(vm.FilteredProjects);
    }

    [Fact]
    public void DeleteProject_WhenDeclined_KeepsProject()
    {
        var vm = CreateViewModel();
        _dialogs.ConfirmResult = false;
        vm.SelectedProject = vm.Projects[0];

        vm.DeleteProjectCommand.Execute(null);

        Assert.Equal(2, vm.Projects.Count);
    }

    [Fact]
    public void DeleteProject_WithoutSelection_DoesNothing()
    {
        var vm = CreateViewModel();

        vm.DeleteProjectCommand.Execute(null);

        Assert.Empty(_dialogs.Confirmations);
        Assert.Equal(2, vm.Projects.Count);
    }

    // ===== Задачи =====

    [Fact]
    public void AddTask_WithSelectedProject_AddsTaskToThatProject()
    {
        var vm = CreateViewModel();
        vm.SelectedTaskProject = vm.Projects[0];

        vm.AddTaskCommand.Execute(null);

        Assert.Equal(4, vm.Tasks.Count);
        var added = vm.Tasks.Last();
        Assert.Equal("Новая задача", added.Title);
        Assert.Equal(ProjectAId, added.ProjectId);
        Assert.Equal(PriorityType.Medium, added.Priority);
        Assert.Equal(TaskStatusType.New, added.Status);
        Assert.True(added.Deadline > DateTime.Now);
    }

    [Fact]
    public void AddTask_WithoutProject_ShowsWarning_AndDoesNotAdd()
    {
        var vm = CreateViewModel();

        vm.AddTaskCommand.Execute(null);

        Assert.Single(_dialogs.Warnings);
        Assert.Equal(3, vm.Tasks.Count);
    }

    [Fact]
    public void DeleteTask_WhenConfirmed_RemovesTask_AndSaves()
    {
        var vm = CreateViewModel();
        vm.SelectedTask = vm.Tasks[1];

        vm.DeleteTaskCommand.Execute(null);

        Assert.Contains("Лабораторная", _dialogs.Confirmations.Single());
        Assert.Equal(2, vm.Tasks.Count);
        Assert.Equal(1, _service.SaveCount);
        Assert.Equal(2, _service.LastSavedTasks.Count);
    }

    [Fact]
    public void DeleteTask_WhenDeclined_KeepsTask_AndDoesNotSave()
    {
        var vm = CreateViewModel();
        _dialogs.ConfirmResult = false;
        vm.SelectedTask = vm.Tasks[1];

        vm.DeleteTaskCommand.Execute(null);

        Assert.Equal(3, vm.Tasks.Count);
        Assert.Equal(0, _service.SaveCount);
    }

    [Fact]
    public void DeleteTask_WithoutSelection_ShowsWarning()
    {
        var vm = CreateViewModel();

        vm.DeleteTaskCommand.Execute(null);

        Assert.Single(_dialogs.Warnings);
        Assert.Equal(3, vm.Tasks.Count);
    }

    [Fact]
    public void FilterTasks_BySelectedProject_ShowsOnlyItsTasks()
    {
        var vm = CreateViewModel();

        vm.SelectedTaskProject = vm.Projects[1];

        var task = Assert.Single(vm.FilteredTasks);
        Assert.Equal("Помыть посуду", task.Title);
    }

    [Fact]
    public void FilterTasks_ByPriority_ShowsMatchingTasks()
    {
        var vm = CreateViewModel();

        vm.SelectedPriorityFilter = PriorityType.High;

        var task = Assert.Single(vm.FilteredTasks);
        Assert.Equal("Курсовая", task.Title);
    }

    [Fact]
    public void FilterTasks_ByStatus_ShowsMatchingTasks()
    {
        var vm = CreateViewModel();

        vm.SelectedStatusFilter = TaskStatusType.Completed;

        var task = Assert.Single(vm.FilteredTasks);
        Assert.Equal("Помыть посуду", task.Title);
    }

    [Fact]
    public void FilterTasks_AppliesProjectPriorityStatusAndSearchTogether()
    {
        var vm = CreateViewModel();

        vm.SelectedTaskProject = vm.Projects[0];
        vm.SelectedStatusFilter = TaskStatusType.New;
        vm.SelectedPriorityFilter = PriorityType.Low;
        vm.TaskSearchText = "лабор";

        var task = Assert.Single(vm.FilteredTasks);
        Assert.Equal("Лабораторная", task.Title);
    }

    [Fact]
    public void FilterTasks_WithNoMatches_ReturnsEmptyList()
    {
        var vm = CreateViewModel();

        vm.TaskSearchText = "несуществующая задача";

        Assert.Empty(vm.FilteredTasks);
    }

    [Fact]
    public void ShowAllTasks_ResetsAllFilters()
    {
        var vm = CreateViewModel();
        vm.SelectedTaskProject = vm.Projects[0];
        vm.SelectedPriorityFilter = PriorityType.Low;
        vm.SelectedStatusFilter = TaskStatusType.New;
        vm.TaskSearchText = "лабор";
        Assert.NotEmpty(vm.FilteredTasks);

        vm.ShowAllTasksCommand.Execute(null);

        Assert.Null(vm.SelectedTaskProject);
        Assert.Null(vm.SelectedPriorityFilter);
        Assert.Null(vm.SelectedStatusFilter);
        Assert.Equal("", vm.TaskSearchText);
        Assert.Equal(3, vm.FilteredTasks.Count);
    }

    // ===== Подзадачи =====

    [Fact]
    public void AddSubTask_WithSelectedTask_AddsSubTask_AndSaves()
    {
        var vm = CreateViewModel();
        vm.SelectedParentTask = vm.Tasks[0];

        vm.AddSubTaskCommand.Execute(null);

        var subTask = Assert.Single(vm.Tasks[0].SubTasks);
        Assert.Equal("Новая подзадача", subTask.Name);
        Assert.False(subTask.IsCompleted);
        Assert.Single(vm.FilteredSubTasks);
        Assert.Equal(1, _service.SaveCount);
    }

    [Fact]
    public void AddSubTask_WithoutSelectedTask_ShowsWarning_AndDoesNotSave()
    {
        var vm = CreateViewModel();

        vm.AddSubTaskCommand.Execute(null);

        Assert.Single(_dialogs.Warnings);
        Assert.Equal(0, _service.SaveCount);
    }

    [Fact]
    public void DeleteSubTask_WhenConfirmed_RemovesSubTask_AndSaves()
    {
        var vm = CreateViewModel();
        var task = vm.Tasks[0];
        task.SubTasks.Add(new SubTaskModel { Name = "Первая", TaskId = task.Id });
        task.SubTasks.Add(new SubTaskModel { Name = "Вторая", TaskId = task.Id });
        vm.SelectedParentTask = task;
        vm.SelectedSubTask = task.SubTasks[0];

        vm.DeleteSubTaskCommand.Execute(null);

        Assert.Contains("Первая", _dialogs.Confirmations.Single());
        var remaining = Assert.Single(task.SubTasks);
        Assert.Equal("Вторая", remaining.Name);
        Assert.Equal(1, _service.SaveCount);
    }

    [Fact]
    public void DeleteSubTask_WithoutSelection_ShowsWarning()
    {
        var vm = CreateViewModel();
        vm.SelectedParentTask = vm.Tasks[0];

        vm.DeleteSubTaskCommand.Execute(null);

        Assert.Single(_dialogs.Warnings);
    }

    [Fact]
    public void SubTaskSearchText_FiltersSubTasksByName()
    {
        var vm = CreateViewModel();
        var task = vm.Tasks[0];
        task.SubTasks.Add(new SubTaskModel { Name = "Введение", TaskId = task.Id });
        task.SubTasks.Add(new SubTaskModel { Name = "Заключение", TaskId = task.Id });
        vm.SelectedParentTask = task;

        vm.SubTaskSearchText = "введ";

        var subTask = Assert.Single(vm.FilteredSubTasks);
        Assert.Equal("Введение", subTask.Name);
    }

    [Fact]
    public void SelectingProject_FillsTasksForSelectedProject()
    {
        var vm = CreateViewModel();

        vm.SelectedSubProject = vm.Projects[0];

        Assert.Equal(2, vm.TasksForSelectedProject.Count);
        Assert.All(vm.TasksForSelectedProject, t => Assert.Equal(ProjectAId, t.ProjectId));
    }

    [Theory]
    [InlineData(true, true, TaskStatusType.Completed)]
    [InlineData(true, false, TaskStatusType.InProgress)]
    [InlineData(false, false, TaskStatusType.InProgress)]
    public void CheckTaskCompletion_SetsStatusFromSubTasks(bool firstDone, bool secondDone, TaskStatusType expected)
    {
        var vm = CreateViewModel();
        var task = vm.Tasks[1];
        task.SubTasks.Add(new SubTaskModel { Name = "A", TaskId = task.Id, IsCompleted = firstDone });
        task.SubTasks.Add(new SubTaskModel { Name = "B", TaskId = task.Id, IsCompleted = secondDone });

        vm.CheckTaskCompletionCommand.Execute(task);

        Assert.Equal(expected, task.Status);
    }

    [Fact]
    public void CheckTaskCompletion_WithoutSubTasks_KeepsStatus()
    {
        var vm = CreateViewModel();
        var task = vm.Tasks[1];
        var original = task.Status;

        vm.CheckTaskCompletionCommand.Execute(task);

        Assert.Equal(original, task.Status);
    }

    [Fact]
    public void CheckTaskCompletion_WithNullTask_DoesNotThrow()
    {
        var vm = CreateViewModel();

        var exception = Record.Exception(() => vm.CheckTaskCompletionCommand.Execute(null));

        Assert.Null(exception);
    }

    // ===== Статистика =====

    [Fact]
    public void Statistics_CountsTasksByStatusAndByProject()
    {
        var vm = CreateViewModel();

        Assert.Equal(
            new[] { "New: 1", "InProgress: 1", "Completed: 1" },
            vm.StatusStatistics);
        Assert.Equal(
            new[] { "Учёба: 2", "Дом: 1" },
            vm.ProjectStatistics);
    }

    [Fact]
    public void Statistics_WhenProjectSelected_CountsStatusesOnlyForThatProject()
    {
        var vm = CreateViewModel();

        vm.SelectedStatisticsProject = vm.Projects[0];

        Assert.Equal(
            new[] { "New: 1", "InProgress: 1", "Completed: 0" },
            vm.StatusStatistics);
        Assert.Equal(
            new[] { "Учёба: 2", "Дом: 1" },
            vm.ProjectStatistics);
    }

    [Fact]
    public void Statistics_AreUpdatedAfterAddingProjectAndTask()
    {
        var vm = CreateViewModel();

        vm.AddProjectCommand.Execute(null);
        vm.SelectedTaskProject = vm.Projects.Last();
        vm.AddTaskCommand.Execute(null);

        Assert.Contains("Новый проект: 1", vm.ProjectStatistics);
        Assert.Contains("New: 2", vm.StatusStatistics);
    }

    // ===== Сохранение =====

    [Fact]
    public void SaveChangesCommand_Saves_AndShowsInfo()
    {
        var vm = CreateViewModel();

        vm.SaveChangesCommand.Execute(null);

        Assert.Equal(1, _service.SaveCount);
        Assert.Single(_dialogs.Infos);
    }

    [Fact]
    public void Save_PassesCurrentCollectionsToService()
    {
        var vm = CreateViewModel();
        vm.AddProjectCommand.Execute(null);

        vm.Save();

        Assert.Equal(3, _service.LastSavedProjects.Count);
        Assert.Equal(3, _service.LastSavedTasks.Count);
    }
}
