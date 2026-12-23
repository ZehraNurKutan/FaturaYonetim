# Fatura / Sipariş Yönetimi

Küçük bir işletmenin müşteri, ürün, sipariş ve fatura kaydını tutan Windows Forms masaüstü uygulaması. Arayüz DevExpress bileşenleriyle kuruludur. Veritabanı SQLite dosyasıdır ve Entity Framework Core ile kullanılır.

Depo: https://github.com/ZehraNurKutan/FaturaYonetim

## Çalıştırma

Gerekenler:

- Windows
- .NET 8 SDK
- Visual Studio 2022 veya üzeri (çözümü açmak için)

```powershell
dotnet restore
dotnet build
dotnet run --project src\FaturaYonetim.WinForms
```

Visual Studio içinde `FaturaYonetim.sln` açılır ve başlangıç projesi `FaturaYonetim.WinForms` seçilir.

İlk giriş: `admin` / `admin`

Veritabanı dosyası uygulama klasöründe değil, kullanıcının yerel klasöründedir:

`%LocalAppData%\FaturaYonetim\fatura.db`

İlk açılışta şema oluşturulur, yönetici hesabı hazırlanır ve ürün yoksa örnek müşteri, sipariş ve fatura kayıtları yazılır. Parola, bağlantı dizesi veya API anahtarı repoda tutulmaz.

## DevExpress

Arayüz `DevExpress.Win` ve `DevExpress.Win.Grid` paketlerini kullanır: `GridControl`, `TextEdit`, `LookUpEdit`, `DateEdit`, `ComboBoxEdit`, `SimpleButton` ve diğer form kontrolleri.

NuGet paketleri deneme derlemesidir. Lisans veya 30 günlük deneme anahtarı yoksa derlemede `DX1000` / `DX1001` uyarısı çıkar. Kişisel anahtar `%AppData%\DevExpress\DevExpress_License.txt` dosyasına konur. Deneme: https://www.devexpress.com/products/try/

## Yapay zeka

`Yapay zeka` ekranı ML.NET ile son 60 günün satışından ürün başına önümüzdeki haftanın miktarını tahmin eder. Yeterli geçmiş varsa SSA zaman serisi, yoksa günlük ortalama kullanılır. Tahmin stokla karşılaştırılır ve tedarik önerisi yazılır. Bulut API anahtarı gerekmez.

## Katmanlar

| Proje | Görev |
| --- | --- |
| `FaturaYonetim.Core` | Varlıklar, enumlar, `OdemeKurali` soyut sınıfı |
| `FaturaYonetim.Data` | `AppDbContext`, SQLite, migration |
| `FaturaYonetim.Services` | İş kuralları, arayüzler, ML.NET tahmini |
| `FaturaYonetim.WinForms` | DevExpress Windows Forms arayüzü |

Teslim edilen arayüz Windows Forms projesidir. Çözümü açınca başlangıç projesi `FaturaYonetim.WinForms` olmalıdır. Yazılı rapor `Rapor/Donem-Projesi-Raporu.pdf` dosyasındadır.

## Ekranlar

- Giriş ve rol ayrımı (yönetici / personel)
- Müşteri, ürün, sipariş ve fatura için ekleme, listeleme, güncelleme, silme
- Fatura PDF dışa aktarma
- Satış raporu
- ML.NET satış tahmini
- Kullanıcı yönetimi ve SQLite yedekleme

## Teknolojiler

- C# / .NET 8
- Windows Forms
- DevExpress WinForms 25.1.3
- SQLite
- Entity Framework Core 8.0.11
- ML.NET 4.0.2
- QuestPDF 2024.12.3
