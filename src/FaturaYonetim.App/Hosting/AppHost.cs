using FaturaYonetim.App.Services;
using FaturaYonetim.App.ViewModels;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Implementations;
using FaturaYonetim.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace FaturaYonetim.App.Hosting;

public static class AppHost
{
    public static IHost Create()
    {
        return Host.CreateDefaultBuilder()
            .ConfigureServices(RegisterServices)
            .Build();
    }

    private static void RegisterServices(HostBuilderContext context, IServiceCollection services)
    {
        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlite(DatabasePaths.GetConnectionString()));

        services.AddSingleton<IDialogService, WindowsDialogService>();
        services.AddSingleton<IFileDialogService, WindowsFileDialogService>();
        services.AddSingleton<IFaturaPdfService, FaturaPdfService>();
        services.AddSingleton<IAppRestarter, WindowsAppRestarter>();
        services.AddTransient<IMusteriService, MusteriService>();
        services.AddTransient<IUrunService, UrunService>();
        services.AddTransient<ISiparisService, SiparisService>();
        services.AddTransient<IFaturaService, FaturaService>();
        services.AddTransient<IRaporService, RaporService>();
        services.AddTransient<IKullaniciService, KullaniciService>();
        services.AddTransient<IYedekService, YedekService>();
        services.AddSingleton<UserSession>();

        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<MusterilerViewModel>();
        services.AddSingleton<UrunlerViewModel>();
        services.AddSingleton<SiparislerViewModel>();
        services.AddSingleton<FaturalarViewModel>();
        services.AddSingleton<RaporlarViewModel>();
        services.AddSingleton<KullanicilarViewModel>();
        services.AddSingleton<YedeklerViewModel>();
        services.AddSingleton<LoginViewModel>();
        services.AddSingleton<MainViewModel>();

        services.AddSingleton<MainWindow>();
    }
}
