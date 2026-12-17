# Fatura / Sipariş Yönetimi

.NET 8 + WPF + MVVM masaüstü uygulaması. Veritabanı kurulum gerektirmeyen SQLite dosyasıdır; ORM katmanı Entity Framework Core ile kuruludur, ileride SQL Server geçişi provider değişikliğiyle yapılır.

## Çözüm yapısı

| Proje | Katman | Görev |
| --- | --- | --- |
| `FaturaYonetim.Core` | Models | Entity ve enum tanımları |
| `FaturaYonetim.Data` | Data | `AppDbContext`, Fluent API, migrations |
| `FaturaYonetim.Services` | Services | İş kuralları ve arayüzler |
| `FaturaYonetim.App` | Views / ViewModels | WPF arayüz, DI, navigasyon |

## NuGet paketleri

**Şimdi kullanılan**

- `CommunityToolkit.Mvvm` 8.4.0
- `MaterialDesignThemes` 5.2.1
- `MaterialDesignColors` 5.2.1
- `Microsoft.Extensions.Hosting` 8.0.1
- `Microsoft.Extensions.DependencyInjection` 8.0.1
- `Microsoft.EntityFrameworkCore.Sqlite` 8.0.11
- `Microsoft.EntityFrameworkCore.Design` 8.0.11
- `QuestPDF` 2024.12.3 (fatura PDF dışa aktarma)
- `LiveChartsCore.SkiaSharpView.WPF` 2.0.0-rc5.4 (rapor grafikleri)

**CLI aracı**

- `dotnet-ef` (global) — `dotnet tool install --global dotnet-ef`

**SQL Server geçişinde eklenecek**

- `Microsoft.EntityFrameworkCore.SqlServer`

## Veritabanı

SQLite dosyası: `%LocalAppData%\FaturaYonetim\fatura.db`

Uygulama açılışında `Database.MigrateAsync()` çalışır.

Yeni migration:

```powershell
dotnet ef migrations add <Ad> --project src\FaturaYonetim.Data --startup-project src\FaturaYonetim.App
```

## Çalıştırma

```powershell
dotnet restore
dotnet build
dotnet run --project src\FaturaYonetim.App
```
