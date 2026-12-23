using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using WpfApp2.Data;
using WpfApp2.Models;

namespace WpfApp2.Services;

/// <summary>
/// Loads and persists project, task, and subtask data in PostgreSQL.
/// </summary>
public sealed class PostgresTodoService(DbContextOptions<TodoDbContext> options) : ITodoService
{
    /// <summary>Reads all projects and tasks together with their subtasks.</summary>
    public (ObservableCollection<ProjectModel> Projects, ObservableCollection<TaskModel> Tasks) Load()
    {
        using var db = new TodoDbContext(options);
        var projects = new ObservableCollection<ProjectModel>(db.Projects.AsNoTracking().OrderBy(x => x.Name).ToList());
        var tasks = new ObservableCollection<TaskModel>(db.Tasks.AsNoTracking()
            .Include(task => task.SubTasks)
            .OrderBy(task => task.Title)
            .ToList());
        return (projects, tasks);
    }

    /// <summary>Synchronizes the current UI collections in one database transaction.</summary>
    public void Save(IEnumerable<ProjectModel> projects, IEnumerable<TaskModel> tasks)
    {
        var projectList = projects.ToList();
        var projectIds = projectList.Select(project => project.Id).ToHashSet();
        var taskList = tasks.Where(task => projectIds.Contains(task.ProjectId)).ToList();
        var taskIds = taskList.Select(task => task.Id).ToHashSet();

        using var db = new TodoDbContext(options);
        using var transaction = db.Database.BeginTransaction();

        var storedProjects = db.Projects.ToDictionary(project => project.Id);
        foreach (var stored in storedProjects.Values.Where(project => !projectIds.Contains(project.Id)))
            db.Projects.Remove(stored);

        foreach (var project in projectList)
        {
            if (storedProjects.TryGetValue(project.Id, out var stored))
            {
                stored.Name = project.Name;
                stored.Color = project.Color;
            }
            else
            {
                db.Projects.Add(project);
            }
        }

        var storedTasks = db.Tasks.Include(task => task.SubTasks).ToDictionary(task => task.Id);
        foreach (var stored in storedTasks.Values.Where(task => !taskIds.Contains(task.Id)))
            db.Tasks.Remove(stored);

        foreach (var task in taskList)
        {
            if (!storedTasks.TryGetValue(task.Id, out var stored))
            {
                db.Tasks.Add(task);
                continue;
            }

            stored.Title = task.Title;
            stored.Description = task.Description;
            stored.Deadline = task.Deadline;
            stored.Priority = task.Priority;
            stored.Status = task.Status;
            stored.ProjectId = task.ProjectId;

            var incomingSubTasks = task.SubTasks ?? [];
            var incomingIds = incomingSubTasks.Select(subTask => subTask.Id).ToHashSet();
            var storedSubTasks = stored.SubTasks.ToDictionary(subTask => subTask.Id);

            foreach (var oldSubTask in storedSubTasks.Values.Where(subTask => !incomingIds.Contains(subTask.Id)))
                db.SubTasks.Remove(oldSubTask);

            foreach (var subTask in incomingSubTasks)
            {
                if (storedSubTasks.TryGetValue(subTask.Id, out var existing))
                {
                    existing.Name = subTask.Name;
                    existing.IsCompleted = subTask.IsCompleted;
                }
                else
                {
                    subTask.TaskId = task.Id;
                    db.SubTasks.Add(subTask);
                }
            }
        }

        db.SaveChanges();
        transaction.Commit();
    }
}
