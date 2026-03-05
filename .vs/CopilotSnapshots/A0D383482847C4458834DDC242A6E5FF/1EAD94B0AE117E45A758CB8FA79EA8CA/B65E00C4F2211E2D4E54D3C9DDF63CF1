// Archivo: DTEManager.UI/App.xaml.cs
using System.Windows;
using DTEManager.Data;
using DTEManager.Services;
using DTEManager.UI.ViewModels;
using Microsoft.Extensions.Logging;

namespace DTEManager.UI;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Logging
        using var loggerFactory = LoggerFactory.Create(builder =>
        {
            builder.AddConsole();
            builder.SetMinimumLevel(LogLevel.Information);
        });

        // Configuración y Datos
        var configLogger = loggerFactory.CreateLogger<ConfigManager>();
        var configManager = new ConfigManager(configLogger);

        // ==========================================================
        // CORRECCIONES AQUÍ: Instanciamos los servicios limpiamente
        // ==========================================================

        // Nuestro nuevo parser ya no pide logger
        var parser = new DteParserService();

        // El DteManagerService pide exactamente 3 parámetros (Config, Parser, Factory)
        var dteService = new DteManagerService(configManager, parser, loggerFactory);

        var dashboardService = new DashboardService();

        // ==========================================================
        // ViewModels
        // ==========================================================
        var dashboardVm = new DashboardViewModel();

        // Nuestro nuevo ProcesarDteViewModel ya no pide parámetros complicados
        var procesarVm = new ProcesarDteViewModel();

        var documentosVm = new DocumentosViewModel();
        var mainVm = new MainViewModel();

        // Window
        var mainWindow = new MainWindow { DataContext = mainVm };
        mainWindow.Show();
    }
}