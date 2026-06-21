using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using WpfApp2.Models;
using WpfApp2.Services;

namespace WpfApp2.ViewModels
{
    public class MainViewModel : INotifyPropertyChanged
    {
        // ===== КОЛЛЕКЦИИ =====

        public ObservableCollection<ProjectModel> Projects { get; set; }
        public ObservableCollection<ProjectModel> FilteredProjects { get; set; }

        public ObservableCollection<TaskModel> Tasks { get; set; }
        public ObservableCollection<TaskModel> FilteredTasks { get; set; }

        public ObservableCollection<TaskModel> TasksForSelectedProject { get; set; }

        public ObservableCollection<SubTaskModel> FilteredSubTasks { get; set; }

        public ObservableCollection<string> StatusStatistics { get; set; }
        public ObservableCollection<string> ProjectStatistics { get; set; }


        // ===== ВЫБРАННЫЕ ОБЪЕКТЫ =====

        private ProjectModel selectedProject;
        public ProjectModel SelectedProject
        {
            get => selectedProject;
            set
            {
                selectedProject = value;
                OnPropertyChanged();
            }
        }

        private ProjectModel selectedTaskProject;
        public ProjectModel SelectedTaskProject
        {
            get => selectedTaskProject;
            set
            {
                selectedTaskProject = value;
                OnPropertyChanged();

                FilterTasks();
            }
        }

        private ProjectModel selectedSubProject;
        public ProjectModel SelectedSubProject
        {
            get => selectedSubProject;
            set
            {
                selectedSubProject = value;
                OnPropertyChanged();

                UpdateTasksForProject();
            }
        }

        private TaskModel selectedTask;
        public TaskModel SelectedTask
        {
            get => selectedTask;
            set
            {
                selectedTask = value;
                OnPropertyChanged();
            }
        }

        private TaskModel selectedParentTask;

        public TaskModel SelectedParentTask
        {
            get => selectedParentTask;
            set
            {
                selectedParentTask = value;
                OnPropertyChanged();

                if (selectedParentTask != null &&
                    selectedParentTask.SubTasks == null)
                {
                    selectedParentTask.SubTasks =
                        new ObservableCollection<SubTaskModel>();
                }

                FilterSubTasks();
            }
        }

        private SubTaskModel selectedSubTask;
        public SubTaskModel SelectedSubTask
        {
            get => selectedSubTask;
            set
            {
                selectedSubTask = value;
                OnPropertyChanged();
            }
        }

        private ProjectModel selectedStatisticsProject;
        public ProjectModel SelectedStatisticsProject
        {
            get => selectedStatisticsProject;
            set
            {
                selectedStatisticsProject = value;
                OnPropertyChanged();
                UpdateStatistics();
            }
        }

        // ===== ПОИСК =====

        private string projectSearchText;
        public string ProjectSearchText
        {
            get => projectSearchText;
            set
            {
                projectSearchText = value;
                OnPropertyChanged();
                FilterProjects();
            }
        }

        private string taskSearchText;
        public string TaskSearchText
        {
            get => taskSearchText;
            set
            {
                taskSearchText = value;
                OnPropertyChanged();
                FilterTasks();
            }
        }

        private string subTaskSearchText;
        public string SubTaskSearchText
        {
            get => subTaskSearchText;
            set
            {
                subTaskSearchText = value;
                OnPropertyChanged();
                FilterSubTasks();
            }
        }



        // ===== ФИЛЬТРЫ =====
        private PriorityType? selectedPriorityFilter;
        public PriorityType? SelectedPriorityFilter
        {
            get => selectedPriorityFilter;
            set
            {
                selectedPriorityFilter = value;
                OnPropertyChanged();
                FilterTasks();
            }
        }

        private TaskStatusType? selectedStatusFilter;
        public TaskStatusType? SelectedStatusFilter
        {
            get => selectedStatusFilter;
            set
            {
                selectedStatusFilter = value;
                OnPropertyChanged();
                FilterTasks();
            }
        }

        // ===== КОМАНДЫ =====

        public RelayCommand AddProjectCommand { get; }
        public RelayCommand DeleteProjectCommand { get; }

        public RelayCommand AddTaskCommand { get; }
        public RelayCommand DeleteTaskCommand { get; }

        public RelayCommand AddSubTaskCommand { get; }
        public RelayCommand DeleteSubTaskCommand { get; }

        public RelayCommand ShowAllTasksCommand { get; }

        public Array Priorities => Enum.GetValues(typeof(PriorityType));
        public Array Statuses => Enum.GetValues(typeof(TaskStatusType));

        // ===== КОНСТРУКТОР =====

        public MainViewModel()
        {
            Projects = new ObservableCollection<ProjectModel>();
            FilteredProjects = new ObservableCollection<ProjectModel>();

            Tasks = new ObservableCollection<TaskModel>();
            FilteredTasks = new ObservableCollection<TaskModel>();

            TasksForSelectedProject = new ObservableCollection<TaskModel>();
            FilteredSubTasks = new ObservableCollection<SubTaskModel>();

            StatusStatistics = new ObservableCollection<string>();
            ProjectStatistics = new ObservableCollection<string>();

            Load();

            AddProjectCommand = new RelayCommand(_ => AddProject());
            DeleteProjectCommand = new RelayCommand(_ => DeleteProject());

            AddTaskCommand = new RelayCommand(_ => AddTask());
            DeleteTaskCommand = new RelayCommand(_ => DeleteTask());

            AddSubTaskCommand = new RelayCommand(_ => AddSubTask());

            DeleteSubTaskCommand = new RelayCommand(_ => DeleteSubTask());

            ShowAllTasksCommand = new RelayCommand(_ => ShowAllTasks());

            FilterProjects();
            FilterTasks();
            UpdateStatistics();
        }


        // ===== ПРОЕКТЫ =====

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

        private void DeleteProject()
        {
            if (SelectedProject == null)
            {
                MessageBox.Show("Выберите проект");
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                $"Удалить проект \"{SelectedProject.Name}\"?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                Projects.Remove(SelectedProject);

                FilterProjects();
                UpdateStatistics();
                Save();
            }
        }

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

        private void ShowAllTasks()
        {
            SelectedTaskProject = null;
            SelectedPriorityFilter = null;
            SelectedStatusFilter = null;
            TaskSearchText = "";

            FilterTasks();
        }

        // ===== СТАТИСТИКА =====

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


        // ===== JSON =====

        public void Save()
        {
            JsonService.Save("tasks.json", Tasks);
            JsonService.Save("projects.json", Projects);
        }

        private void Load()
        {
            Tasks = JsonService.Load<ObservableCollection<TaskModel>>
                ("tasks.json")
                ?? new ObservableCollection<TaskModel>();

            Projects = JsonService.Load<ObservableCollection<ProjectModel>>
                ("projects.json")
                ?? new ObservableCollection<ProjectModel>();
        }


        // ===== INotifyPropertyChanged =====

        public event PropertyChangedEventHandler PropertyChanged;

        private void OnPropertyChanged(
            [CallerMemberName] string propertyName = "")
        {
            PropertyChanged?.Invoke(this,
                new PropertyChangedEventArgs(propertyName));
        }
    }
}