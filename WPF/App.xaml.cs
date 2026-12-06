using System.Windows;
using Core.Storage;
using Core.Storage.Ef;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using WPF.ViewModels;

namespace WPF
{
    public partial class App : Application
    {
        private ServiceProvider? _serviceProvider;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var choice = MessageBox.Show(
                "Kasutada EF Core'i?\n\nJah (Yes) = EF Core\nEi (No) = ADO.NET (SqlWorldStorage)",
                "Storage valik (DI)",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            bool useEfCore = choice == MessageBoxResult.Yes;

            var services = new ServiceCollection();

            if (useEfCore)
            {
                services.AddDbContextFactory<CrazyUniverseDbContext>(options =>
                    options.UseSqlServer(CrazyUniverseDbContext.DefaultConnectionString));

                services.AddSingleton<IWorldStorage, EfWorldStorage>();
            }
            else
            {
                services.AddSingleton<IWorldStorage>(_ =>
                    new SqlWorldStorage(CrazyUniverseDbContext.DefaultConnectionString));
            }

            services.AddTransient<MainViewModel>();
            services.AddTransient<MainWindow>();

            _serviceProvider = services.BuildServiceProvider();

            var mainWindow = _serviceProvider.GetRequiredService<MainWindow>();
            mainWindow.DataContext = _serviceProvider.GetRequiredService<MainViewModel>();
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _serviceProvider?.Dispose();
            base.OnExit(e);
        }
    }
}