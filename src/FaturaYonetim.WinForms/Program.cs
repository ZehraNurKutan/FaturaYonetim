using System.Globalization;
using DevExpress.LookAndFeel;
using DevExpress.XtraEditors;
using FaturaYonetim.Data;
using FaturaYonetim.Services.Implementations;
using FaturaYonetim.Services.Interfaces;
using FaturaYonetim.WinForms.Forms;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;

namespace FaturaYonetim.WinForms;

internal static class Program
{
    public static ServiceProvider Services { get; private set; } = null!;

    [STAThread]
    private static void Main()
    {
        var kultur = new CultureInfo("tr-TR");
        CultureInfo.DefaultThreadCurrentCulture = kultur;
        CultureInfo.DefaultThreadCurrentUICulture = kultur;
        Thread.CurrentThread.CurrentCulture = kultur;
        Thread.CurrentThread.CurrentUICulture = kultur;

        ApplicationConfiguration.Initialize();
        WindowsFormsSettings.LoadApplicationSettings();
        WindowsFormsSettings.DefaultFont = new Font("Segoe UI", 9.5f);
        UserLookAndFeel.Default.SetSkinStyle(SkinStyle.Office2019Colorful);
        QuestPDF.Settings.License = LicenseType.Community;

        var services = new ServiceCollection();
        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlite(DatabasePaths.GetConnectionString()));
        services.AddTransient<IMusteriService, MusteriService>();
        services.AddTransient<IUrunService, UrunService>();
        services.AddTransient<ISiparisService, SiparisService>();
        services.AddTransient<IFaturaService, FaturaService>();
        services.AddTransient<IRaporService, RaporService>();
        services.AddTransient<IKullaniciService, KullaniciService>();
        services.AddTransient<IYedekService, YedekService>();
        services.AddTransient<ISatisTahminService, SatisTahminService>();
        Services = services.BuildServiceProvider();

        try
        {
            using var scope = Services.CreateScope();
            var factory = scope.ServiceProvider.GetRequiredService<IDbContextFactory<AppDbContext>>();
            using var db = factory.CreateDbContext();
            db.Database.Migrate();
            scope.ServiceProvider.GetRequiredService<IKullaniciService>().EnsureDefaultAdminAsync().GetAwaiter().GetResult();
            DemoVeri.EnsureAsync(db).GetAwaiter().GetResult();
            db.Database.ExecuteSqlRaw("PRAGMA wal_checkpoint(TRUNCATE);");
        }
        catch (Exception ex)
        {
            XtraMessageBox.Show(ex.Message, "Başlatma hatası", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using var login = new LoginForm();
        if (login.ShowDialog() != DialogResult.OK || login.Kullanici is null)
        {
            return;
        }

        Application.Run(new MainForm(login.Kullanici));
    }
}
