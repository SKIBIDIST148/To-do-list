using System.Collections.ObjectModel;
using WpfApp2.Models;

namespace WpfApp2.Services;

/// <summary>Abstraction over loading and saving projects, tasks, and subtasks.</summary>
public interface ITodoService
{
    /// <summary>Reads all projects and tasks together with their subtasks.</summary>
    (ObservableCollection<ProjectModel> Projects, ObservableCollection<TaskModel> Tasks) Load();

    /// <summary>Saves the current projects and tasks.</summary>
    void Save(IEnumerable<ProjectModel> projects, IEnumerable<TaskModel> tasks);
}
