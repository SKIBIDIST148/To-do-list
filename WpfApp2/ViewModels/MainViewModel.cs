using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System.Collections.ObjectModel;
using System.Windows;
using Microsoft.EntityFrameworkCore;
using WpfApp2.Data;
using WpfApp2.Models;
using WpfApp2.Services;

namespace WpfApp2.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        // ===== КОЛЛЕКЦИИ =====

        public ObservableCollection<ProjectModel> Projects { get; set; } = new();
        public ObservableCollection<ProjectModel> FilteredProjects { get; set; } = new();

        public ObservableCollection<TaskModel> Tasks { get; set; } = new();
        public ObservableCollection<TaskModel> FilteredTasks { get; set; } = new();

        public ObservableCollection<TaskModel> TasksForSelectedProject { get; set; } = new();

        public ObservableCollection<SubTaskModel> FilteredSubTasks { get; set; } = new();

        public ObservableCollection<string> StatusStatistics { get; set; } = new();
        public ObservableCollection<string> ProjectStatistics { get; set; } = new();


        // ===== ВЫБРАННЫЕ ОБЪЕКТЫ =====
        [ObservableProperty]
        private ProjectModel? selectedProject;

        [ObservableProperty]
        private ProjectModel? selectedTaskProject;


        [ObservableProperty]
        private ProjectModel? selectedSubProject;


        [ObservableProperty]
        private TaskModel? selectedTask;


        [ObservableProperty]
        private TaskModel? selectedParentTask;


        [ObservableProperty]
        private SubTaskModel? selectedSubTask;


        [ObservableProperty]
        private ProjectModel? selectedStatisticsProject;

        // ===== ПОИСК =====
        [ObservableProperty]
        private string? projectSearchText;


        [ObservableProperty]
        private string? taskSearchText;


        [ObservableProperty]
        private string? subTaskSearchText;

        // ===== ФИЛЬТРЫ =====
        [ObservableProperty]
        private PriorityType? selectedPriorityFilter;

        [ObservableProperty]
        private TaskStatusType? selectedStatusFilter;

        // ===== КОМАНДЫ =====

        public Array Priorities => Enum.GetValues(typeof(PriorityType));
        public Array Statuses => Enum.GetValues(typeof(TaskStatusType));

        // ===== КОНСТРУКТОР =====

        private readonly PostgresTodoService _dataService;

        public MainViewModel()
        {
            var connectionString = Environment.GetEnvironmentVariable("TODO_DB_CONNECTION");
            if (string.IsNullOrWhiteSpace(connectionString))
                throw new InvalidOperationException("Не задана переменная окружения TODO_DB_CONNECTION. Настройте PostgreSQL согласно README.md.");

            var options = new DbContextOptionsBuilder<TodoDbContext>()
                .UseNpgsql(connectionString)
                .Options;
            _dataService = new PostgresTodoService(options);

            Load();

            FilterProjects();
            FilterTasks();
            UpdateStatistics();
        }

        [RelayCommand]
        private void SaveChanges()
        {
            Save();

            MessageBox.Show(
                "Изменения успешно сохранены!",
                "Сохранение",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }



        // ===== ПРОЕКТЫ =====

        [RelayCommand]
        private void AddProject()
        {
            Projects.Add(new ProjectModel()
            {
                Name = "Новый проект",
                Color = "White"
            });

            FilterProjects();
            UpdateStatistics();
        }

        [RelayCommand]
        private void DeleteProject()
        {
            if (SelectedProject == null)
                return;

            var result = MessageBox.Show(
                "Удалить проект?",
                "Подтверждение",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Projects.Remove(SelectedProject);

                FilterProjects();
                UpdateStatistics();
            }
        }

        [RelayCommand]
        private void FilterProjects()
        {
            FilteredProjects.Clear();

            foreach (var p in Projects)
            {
                if (string.IsNullOrWhiteSpace(ProjectSearchText) ||
                    p.Name.ToLower().Contains(ProjectSearchText.ToLower()))
                {
                    FilteredProjects.Add(p);
                }
            }
        }


        // ===== ЗАДАЧИ =====

        [RelayCommand]
        private void AddTask()
        {
            if (SelectedTaskProject == null)
            {
                MessageBox.Show("Выберите проект");
                return;
            }

            Tasks.Add(new TaskModel()
            {
                Title = "Новая задача",
                Deadline = DateTime.Now.AddDays(1),
                Priority = PriorityType.Medium,
                Status = TaskStatusType.New,
                ProjectId = SelectedTaskProject.Id
            });

            FilterTasks();
            UpdateStatistics();
        }

        [RelayCommand]
        private void DeleteTask()
        {
            if (SelectedTask == null)
            {
                MessageBox.Show("Выберите задачу");
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Удалить задачу \"{SelectedTask.Title}\"?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Tasks.Remove(SelectedTask);

                FilterTasks();
                UpdateStatistics();
                Save();
            }
        }

        [RelayCommand]
        private void UpdateTasksForProject()
        {
            TasksForSelectedProject.Clear();

            if (SelectedSubProject == null)
                return;

            foreach (var task in Tasks.Where(t =>
                         t.ProjectId == SelectedSubProject.Id))
            {
                TasksForSelectedProject.Add(task);
            }
        }

        [RelayCommand]
        private void FilterTasks()
        {
            FilteredTasks.Clear();

            IEnumerable<TaskModel> result = Tasks;

            if (SelectedTaskProject != null)
                result = result.Where(t =>
                    t.ProjectId == SelectedTaskProject.Id);

            if (SelectedPriorityFilter != null)
            {
                result = result.Where(t =>
                    t.Priority == SelectedPriorityFilter);
            }

            if (SelectedStatusFilter != null)
            {
                result = result.Where(t =>
                    t.Status == SelectedStatusFilter);
            }

            if (!string.IsNullOrWhiteSpace(TaskSearchText))
            {
                result = result.Where(t =>
                    t.Title.ToLower()
                    .Contains(TaskSearchText.ToLower()));
            }

            foreach (var task in result)
                FilteredTasks.Add(task);
        }


        // ===== ПОДЗАДАЧИ =====

        [RelayCommand]
        private void AddSubTask()
        {
            if (SelectedParentTask == null)
            {
                MessageBox.Show("Выберите задачу");
                return;
            }

            if (SelectedParentTask.SubTasks == null)
                SelectedParentTask.SubTasks =
                    new ObservableCollection<SubTaskModel>();

            SelectedParentTask.SubTasks.Add(
                new SubTaskModel()
                {
                    Name = "Новая подзадача",
                    IsCompleted = false
                });

            FilterSubTasks();

            Save();
        }

        [RelayCommand]
        private void DeleteSubTask()
        {
            if (SelectedParentTask == null ||
                SelectedSubTask == null)
            {
                MessageBox.Show("Выберите подзадачу");
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Удалить подзадачу \"{SelectedSubTask.Name}\"?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                SelectedParentTask.SubTasks.Remove(SelectedSubTask);

                FilterSubTasks();

                CheckTaskCompletion(SelectedParentTask);

                Save();
            }
        }

        [RelayCommand]
        private void CheckTaskCompletion(TaskModel task)
        {
            if (task == null)
                return;

            if (task.SubTasks == null ||
                task.SubTasks.Count == 0)
                return;

            bool allDone =
                task.SubTasks.All(s => s.IsCompleted);

            if (allDone)
                task.Status = TaskStatusType.Completed;
            else
                task.Status = TaskStatusType.InProgress;

            FilterTasks();
            UpdateStatistics();
        }

        [RelayCommand]
        private void FilterSubTasks()
        {
            FilteredSubTasks.Clear();

            if (SelectedParentTask == null)
                return;

            if (SelectedParentTask.SubTasks == null)
                return;

            IEnumerable<SubTaskModel> result =
                SelectedParentTask.SubTasks;

            if (!string.IsNullOrWhiteSpace(SubTaskSearchText))
            {
                result = result.Where(s =>
                    s.Name.ToLower()
                    .Contains(SubTaskSearchText.ToLower()));
            }

            foreach (var subTask in result)
                FilteredSubTasks.Add(subTask);
        }

        [RelayCommand]
        private void ShowAllTasks()
        {
            SelectedTaskProject = null;
            SelectedPriorityFilter = null;
            SelectedStatusFilter = null;
            TaskSearchText = "";

            FilterTasks();
        }

        // ===== СТАТИСТИКА =====
        [RelayCommand]
        private void UpdateStatistics()
        {
            StatusStatistics.Clear();
            ProjectStatistics.Clear();

            IEnumerable<TaskModel> tasksForStatistics = Tasks;

            if (SelectedStatisticsProject != null)
            {
                tasksForStatistics = Tasks.Where(t =>
                    t.ProjectId == SelectedStatisticsProject.Id);
            }

            foreach (TaskStatusType status in
                     Enum.GetValues(typeof(TaskStatusType)))
            {
                int count = tasksForStatistics.Count(t =>
                    t.Status == status);

                StatusStatistics.Add(
                    $"{status}: {count}");
            }

            foreach (var project in Projects)
            {
                int count = Tasks.Count(t =>
                    t.ProjectId == project.Id);

                ProjectStatistics.Add(
                    $"{project.Name}: {count}");
            }
        }


        // ===== PostgreSQL =====

        public void Save()
        {
            _dataService.Save(Projects, Tasks);
        }

        private void Load()
        {
            var data = _dataService.Load();
            Projects = data.Projects;
            Tasks = data.Tasks;
        }

        //-----------

        partial void OnProjectSearchTextChanged(string? value)
        {
            FilterProjects();
        }

        partial void OnTaskSearchTextChanged(string? value)
        {
            FilterTasks();
        }

        partial void OnSubTaskSearchTextChanged(string? value)
        {
            FilterSubTasks();
        }

        partial void OnSelectedTaskProjectChanged(ProjectModel? value)
        {
            FilterTasks();
        }

        partial void OnSelectedSubProjectChanged(ProjectModel? value)
        {
            UpdateTasksForProject();
        }

        partial void OnSelectedStatisticsProjectChanged(ProjectModel? value)
        {
            UpdateStatistics();
        }

        partial void OnSelectedParentTaskChanged(TaskModel? value)
        {
            if (value != null && value.SubTasks == null)
                value.SubTasks = new ObservableCollection<SubTaskModel>();

            FilterSubTasks();
        }

        partial void OnSelectedPriorityFilterChanged(PriorityType? value)
        {
            FilterTasks();
        }

        partial void OnSelectedStatusFilterChanged(TaskStatusType? value)
        {
            FilterTasks();
        }
    }
}