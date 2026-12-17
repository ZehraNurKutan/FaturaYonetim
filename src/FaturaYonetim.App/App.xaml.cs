using System.Windows;
using System.Windows.Threading;
using FaturaYonetim.App.Hosting;
using FaturaYonetim.App.Theming;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Interfaces;
using QuestPDF.Infrastructure;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FaturaYonetim.App;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        QuestPDF.Settings.License = LicenseType.Community;
        try
        {
            ThemeManager.Apply(false, animate: false);
        }
        catch
        {
            // Tema uygulanamazsa varsayılan kaynaklarla devam et.
        }

        DispatcherUnhandledException += OnDispatcherUnhandledException;

        _host = AppHost.Create();
        await _host.StartAsync();

        await using (var scope = _host.Services.CreateAsyncScope())
        {
            var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
            await using var db = await factory.CreateDbContextAsync();
            await db.Database.MigrateAsync();
            var kullaniciService = scope.ServiceProvider.GetRequiredService<IKullaniciService>();
            await kullaniciService.EnsureDefaultAdminAsync();
        }

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        MainWindow = mainWindow;
        mainWindow.Show();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }

    private static void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
    {
        var message = e.Exception.Message;
        if (e.Exception.InnerException is not null)
        {
            message += Environment.NewLine + Environment.NewLine + e.Exception.InnerException.Message;
        }

        MessageBox.Show(
            message,
            "Beklenmeyen Hata",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
