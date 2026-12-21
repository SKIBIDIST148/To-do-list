using System.Windows;
using Microsoft.EntityFrameworkCore;
using WpfApp2.Data;
using WpfApp2.Services;
using WpfApp2.ViewModels;

namespace WpfApp2
{
    /// <summary>Configures the PostgreSQL-backed WPF application at startup.</summary>
    public partial class App : Application
    {
        /// <summary>Checks the database connection, applies migrations, and opens the main window.</summary>
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            try
            {
                var connectionString = Environment.GetEnvironmentVariable("TODO_DB_CONNECTION");
                if (string.IsNullOrWhiteSpace(connectionString))
                    throw new InvalidOperationException("Не задана переменная окружения TODO_DB_CONNECTION.");

                var options = new DbContextOptionsBuilder<TodoDbContext>()
                    .UseNpgsql(connectionString)
                    .Options;

                using (var db = new TodoDbContext(options))
                {
                    db.Database.Migrate();
                }

                LegacyJsonImporter.ImportIfNeeded(options);
                var window = new MainWindow(new MainViewModel());
                MainWindow = window;
                window.Show();
            }
            catch (Exception exception)
            {
                MessageBox.Show(
                    $"Не удалось запустить приложение. Проверьте, что PostgreSQL работает, база создана и TODO_DB_CONNECTION задана правильно.\n\n{exception.Message}",
                    "Ошибка PostgreSQL", MessageBoxButton.OK, MessageBoxImage.Error);
                Shutdown(-1);
            }
        }
    }
}
