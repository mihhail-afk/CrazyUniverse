using System;
using System.Windows;
using Core.Storage;
using Microsoft.Extensions.DependencyInjection;
using WPF.ViewModels;

namespace WPF
{
    public partial class App : Application
    {
        public static IServiceProvider? Services { get; private set; }

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var services = new ServiceCollection();

            services.AddSingleton<IWorldStorage>(_ =>
                new SqlWorldStorage(
                    "Server=(localdb)\\MSSQLLocalDB;Database=CrazyUniverseDb;Integrated Security=True;TrustServerCertificate=True;"));
            services.AddTransient<MainViewModel>();
            services.AddTransient<MainWindow>();

            Services = services.BuildServiceProvider();

            var mainWindow = Services.GetRequiredService<MainWindow>();
            mainWindow.DataContext = Services.GetRequiredService<MainViewModel>();
            mainWindow.Show();
        }
    }
}