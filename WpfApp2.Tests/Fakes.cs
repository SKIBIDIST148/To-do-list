using System.Collections.ObjectModel;
using WpfApp2.Models;
using WpfApp2.Services;

namespace WpfApp2.Tests;

/// <summary>In-memory data service that records what was saved.</summary>
internal sealed class FakeTodoService : ITodoService
{
    public ObservableCollection<ProjectModel> Projects { get; set; } = new();
    public ObservableCollection<TaskModel> Tasks { get; set; } = new();

    public int LoadCount { get; private set; }
    public int SaveCount { get; private set; }
    public List<ProjectModel> LastSavedProjects { get; private set; } = new();
    public List<TaskModel> LastSavedTasks { get; private set; } = new();

    public (ObservableCollection<ProjectModel> Projects, ObservableCollection<TaskModel> Tasks) Load()
    {
        LoadCount++;
        return (Projects, Tasks);
    }

    public void Save(IEnumerable<ProjectModel> projects, IEnumerable<TaskModel> tasks)
    {
        SaveCount++;
        LastSavedProjects = projects.ToList();
        LastSavedTasks = tasks.ToList();
    }
}

/// <summary>Dialog service that answers every confirmation with a fixed result and records messages.</summary>
internal sealed class FakeDialogService : IDialogService
{
    public bool ConfirmResult { get; set; } = true;
    public List<string> Confirmations { get; } = new();
    public List<string> Infos { get; } = new();
    public List<string> Warnings { get; } = new();

    public bool Confirm(string message, string title)
    {
        Confirmations.Add(message);
        return ConfirmResult;
    }

    public void ShowInfo(string message, string title) => Infos.Add(message);

    public void ShowWarning(string message, string title) => Warnings.Add(message);
}
