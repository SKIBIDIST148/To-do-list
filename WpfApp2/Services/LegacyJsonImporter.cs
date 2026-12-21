using System.Collections.ObjectModel;
using System.IO;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using WpfApp2.Data;
using WpfApp2.Models;

namespace WpfApp2.Services;

/// <summary>Imports the former tasks.json and projects.json files once, if they exist.</summary>
public static class LegacyJsonImporter
{
    private const string ImportKey = "legacy_json_import_v1";

    /// <summary>Imports files from the application folder and records completion in PostgreSQL.</summary>
    public static void ImportIfNeeded(DbContextOptions<TodoDbContext> options)
    {
        using var db = new TodoDbContext(options);
        db.Database.ExecuteSqlRaw("CREATE TABLE IF NOT EXISTS app_metadata (\"Key\" varchar(100) PRIMARY KEY, \"Value\" text NOT NULL)");

        if (db.Database.SqlQueryRaw<string>("SELECT \"Value\" AS \"Value\" FROM app_metadata WHERE \"Key\" = {0}", ImportKey).Any())
            return;

        var baseDirectory = AppContext.BaseDirectory;
        var projects = ReadIfPresent<ObservableCollection<ProjectModel>>(Path.Combine(baseDirectory, "projects.json")) ?? [];
        var tasks = ReadIfPresent<ObservableCollection<TaskModel>>(Path.Combine(baseDirectory, "tasks.json")) ?? [];
        var projectIds = projects.Select(project => project.Id).ToHashSet();
        var validTasks = tasks.Where(task => projectIds.Contains(task.ProjectId)).ToList();

        using var transaction = db.Database.BeginTransaction();
        var existingProjects = db.Projects.Select(project => project.Id).ToHashSet();
        foreach (var project in projects.Where(project => !existingProjects.Contains(project.Id)))
            db.Projects.Add(project);

        var existingTasks = db.Tasks.Select(task => task.Id).ToHashSet();
        foreach (var task in validTasks.Where(task => !existingTasks.Contains(task.Id)))
            db.Tasks.Add(task);
        db.SaveChanges();

        db.Database.ExecuteSqlRaw("INSERT INTO app_metadata (\"Key\", \"Value\") VALUES ({0}, {1}) ON CONFLICT (\"Key\") DO NOTHING", ImportKey, DateTimeOffset.UtcNow.ToString("O"));
        transaction.Commit();
    }

    private static T? ReadIfPresent<T>(string path)
    {
        if (!File.Exists(path))
            return default;

        return JsonSerializer.Deserialize<T>(File.ReadAllText(path), new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        });
    }
}
