using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Core.Rules;
using FaturaYonetim.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaYonetim.WinForms.Forms;

internal sealed class SiparisPanel : XtraUserControl
{
    private readonly GridView _view;
    private readonly DevExpress.XtraGrid.GridControl _grid;
    private readonly LookUpEdit _musteri = new() { Dock = DockStyle.Top };
    private readonly LookUpEdit _urun = new() { Dock = DockStyle.Top };
    private readonly TextEdit _miktar = Ui.Metin();
    private readonly DateEdit _teslim = new() { Dock = DockStyle.Top };
    private readonly ComboBoxEdit _durum = new() { Dock = DockStyle.Top };
    private readonly ListBoxControl _satirlar = new() { Dock = DockStyle.Top, Height = 120 };
    private readonly List<SiparisKalemi> _kalemler = [];
    private List<Urun> _urunler = [];
    private int? _secili;

    public SiparisPanel()
    {
        _grid = Ui.Grid(out _view);
        _miktar.Text = "1";
        _durum.Properties.Items.AddRange(new[] { "Beklemede", "Onaylandı", "Kargoda", "Tamamlandı", "İptal" });
        _durum.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        var sag = new PanelControl { Dock = DockStyle.Right, Width = 320, Padding = new Padding(10), AutoScroll = true };
        var kaydet = Ui.Dugme("Siparişi kaydet");
        var satirEkle = Ui.Dugme("Satır ekle");
        var durumKaydet = Ui.Dugme("Durumu güncelle");
        var sil = Ui.Dugme("Sil");
        kaydet.Click += async (_, _) => await KaydetAsync();
        satirEkle.Click += (_, _) => SatirEkle();
        durumKaydet.Click += async (_, _) => await DurumAsync();
        sil.Click += async (_, _) => await SilAsync();
        sag.Controls.Add(sil);
        sag.Controls.Add(durumKaydet);
        sag.Controls.Add(_durum);
        sag.Controls.Add(Ui.Etiket("Seçili sipariş durumu"));
        sag.Controls.Add(kaydet);
        sag.Controls.Add(_satirlar);
        sag.Controls.Add(satirEkle);
        sag.Controls.Add(_miktar);
        sag.Controls.Add(Ui.Etiket("Miktar"));
        sag.Controls.Add(_urun);
        sag.Controls.Add(Ui.Etiket("Ürün"));
        sag.Controls.Add(_teslim);
        sag.Controls.Add(Ui.Etiket("Teslim tarihi"));
        sag.Controls.Add(_musteri);
        sag.Controls.Add(Ui.Etiket("Müşteri *"));

        _view.FocusedRowChanged += (_, _) =>
        {
            if (!Ui.Kimlik(_view.GetFocusedRowCellValue("Id"), out var id)) return;
            _secili = id;
            _durum.Text = _view.GetFocusedRowCellValue("Durum")?.ToString() ?? "Beklemede";
        };
        Controls.Add(_grid);
        Controls.Add(sag);
        Load += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync()
    {
        try
        {
            var musteriler = await Program.Services.GetRequiredService<IMusteriService>().GetAllAsync();
            Ui.Liste(_musteri, musteriler.ToList(), "TamAd", "Müşteri", "Müşteri seçin");
            _urunler = (await Program.Services.GetRequiredService<IUrunService>().GetAllAsync()).ToList();
            Ui.Liste(_urun, _urunler, "UrunAdi", "Ürün", "Ürün seçin");

            var siparisler = await Program.Services.GetRequiredService<ISiparisService>().GetAllAsync();
            _grid.DataSource = siparisler.Select(x => new
            {
                x.Id,
                Musteri = x.Musteri.TamAd,
                Tarih = x.SiparisTarihi.ToString("dd.MM.yyyy"),
                Teslim = x.TeslimTarihi?.ToString("dd.MM.yyyy"),
                Durum = Ui.SiparisDurumYazi(x.Durum),
                x.ToplamTutar
            }).ToList();
            Ui.Bitir(_view);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void SatirEkle()
    {
        if (!Ui.Kimlik(_urun.EditValue, out var urunId) || !decimal.TryParse(_miktar.Text, out var miktar) || miktar <= 0)
        {
            Ui.Bilgi("Ürün seçin ve miktarı sıfırdan büyük girin.");
            return;
        }

        var urun = _urunler.First(x => x.Id == urunId);
        _kalemler.Add(new SiparisKalemi
        {
            UrunId = urun.Id,
            Miktar = miktar,
            BirimFiyat = urun.BirimFiyat,
            AraToplam = Math.Round(miktar * urun.BirimFiyat, 2)
        });
        _satirlar.Items.Add($"{urun.UrunAdi}  x {miktar:0.##}  = {miktar * urun.BirimFiyat:N2}");
    }

    private async Task KaydetAsync()
    {
        try
        {
            if (!Ui.Kimlik(_musteri.EditValue, out var musteriId))
            {
                Ui.Bilgi("Müşteri seçin.");
                return;
            }

            if (_kalemler.Count == 0)
            {
                Ui.Bilgi("En az bir ürün satırı ekleyin.");
                return;
            }

            await Program.Services.GetRequiredService<ISiparisService>().CreateAsync(new Siparis
            {
                MusteriId = musteriId,
                TeslimTarihi = _teslim.EditValue as DateTime? ?? (_teslim.DateTime == DateTime.MinValue ? null : _teslim.DateTime),
                Kalemler = _kalemler.ToList()
            });
            _kalemler.Clear();
            _satirlar.Items.Clear();
            await YukleAsync();
            Ui.Bilgi("Sipariş kaydedildi. Stok düşüldü.");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task DurumAsync()
    {
        if (_secili is null || string.IsNullOrWhiteSpace(_durum.Text))
        {
            Ui.Bilgi("Listeden sipariş ve durum seçin.");
            return;
        }

        try
        {
            var durum = Ui.SiparisDurumOku(_durum.Text);
            await Program.Services.GetRequiredService<ISiparisService>().UpdateDurumAsync(_secili.Value, durum);
            await YukleAsync();
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task SilAsync()
    {
        if (_secili is null || !Ui.Onay("Seçili sipariş silinsin mi?")) return;
        try
        {
            await Program.Services.GetRequiredService<ISiparisService>().DeleteAsync(_secili.Value);
            await YukleAsync();
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }
}

internal sealed class FaturaPanel : XtraUserControl
{
    private readonly GridView _view;
    private readonly DevExpress.XtraGrid.GridControl _grid;
    private readonly LookUpEdit _siparis = new() { Dock = DockStyle.Top };
    private readonly ComboBoxEdit _odeme = new() { Dock = DockStyle.Top };
    private readonly LabelControl _detay = new() { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical };
    private int? _secili;

    public FaturaPanel()
    {
        _grid = Ui.Grid(out _view);
        _odeme.Properties.Items.AddRange(new[] { "Bekliyor", "Kısmi", "Ödendi" });
        _odeme.Properties.TextEditStyle = DevExpress.XtraEditors.Controls.TextEditStyles.DisableTextEditor;

        var sag = new PanelControl { Dock = DockStyle.Right, Width = 340, Padding = new Padding(10), AutoScroll = true };
        var olustur = Ui.Dugme("Fatura oluştur");
        var odemeKaydet = Ui.Dugme("Ödeme durumunu kaydet");
        var pdf = Ui.Dugme("PDF dışa aktar");
        var sil = Ui.Dugme("Sil");
        olustur.Click += async (_, _) => await OlusturAsync();
        odemeKaydet.Click += async (_, _) => await OdemeAsync();
        pdf.Click += async (_, _) => await PdfAsync();
        sil.Click += async (_, _) => await SilAsync();
        sag.Controls.Add(sil);
        sag.Controls.Add(pdf);
        sag.Controls.Add(odemeKaydet);
        sag.Controls.Add(_odeme);
        sag.Controls.Add(Ui.Etiket("Ödeme durumu"));
        sag.Controls.Add(_detay);
        sag.Controls.Add(olustur);
        sag.Controls.Add(_siparis);
        sag.Controls.Add(Ui.Etiket("Faturalanmamış sipariş"));

        _view.FocusedRowChanged += async (_, _) => await SecAsync();
        Controls.Add(_grid);
        Controls.Add(sag);
        Load += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync()
    {
        try
        {
            var service = Program.Services.GetRequiredService<IFaturaService>();
            var faturalar = await service.GetAllAsync();
            _grid.DataSource = faturalar.Select(x => new
            {
                x.Id,
                x.FaturaNo,
                Musteri = x.Siparis.Musteri.TamAd,
                Tarih = x.FaturaTarihi.ToString("dd.MM.yyyy"),
                Odeme = Ui.OdemeYazi(x.OdemeDurumu),
                x.GenelToplam
            }).ToList();
            var acik = await service.GetFaturalanabilirSiparislerAsync();
            Ui.Liste(_siparis, acik.Select(x => new { x.Id, Ad = $"#{x.Id}  {x.Musteri.TamAd}  {x.ToplamTutar:N2}" }).ToList(), "Ad", "Sipariş", "Sipariş seçin");
            Ui.Bitir(_view);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task SecAsync()
    {
        if (!Ui.Kimlik(_view.GetFocusedRowCellValue("Id"), out var id)) return;
        _secili = id;
        var fatura = await Program.Services.GetRequiredService<IFaturaService>().GetByIdAsync(id);
        if (fatura is null) return;
        var kural = OdemeKurali.Olustur(fatura.OdemeDurumu);
        _odeme.Text = Ui.OdemeYazi(fatura.OdemeDurumu);
        var kalan = fatura.OdemeDurumu == OdemeDurumu.Kismi
            ? "Kalan tutar bu kayıtta ayrıca tutulmuyor."
            : $"Kalan: {kural.KalanTutar(fatura.GenelToplam):N2} TL";
        _detay.Text =
            $"{fatura.FaturaNo}{Environment.NewLine}{fatura.Siparis.Musteri.TamAd}{Environment.NewLine}" +
            $"Ara toplam {fatura.ToplamTutar:N2}  KDV {fatura.KDVTutari:N2}  Genel {fatura.GenelToplam:N2}{Environment.NewLine}" +
            $"{kural.Aciklama} {kalan}";
    }

    private async Task OlusturAsync()
    {
        if (!Ui.Kimlik(_siparis.EditValue, out var siparisId))
        {
            Ui.Bilgi("Faturalanacak siparişi seçin.");
            return;
        }

        try
        {
            var fatura = await Program.Services.GetRequiredService<IFaturaService>().CreateFromSiparisAsync(siparisId);
            await YukleAsync();
            Ui.Bilgi(fatura.FaturaNo + " oluşturuldu.");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task OdemeAsync()
    {
        if (_secili is null || string.IsNullOrWhiteSpace(_odeme.Text)) return;
        try
        {
            await Program.Services.GetRequiredService<IFaturaService>()
                .UpdateOdemeDurumuAsync(_secili.Value, Ui.OdemeOku(_odeme.Text));
            await YukleAsync();
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task PdfAsync()
    {
        if (_secili is null)
        {
            Ui.Bilgi("PDF için listeden fatura seçin.");
            return;
        }

        try
        {
            var fatura = await Program.Services.GetRequiredService<IFaturaService>().GetByIdAsync(_secili.Value);
            if (fatura is null) return;
            using var dialog = new SaveFileDialog { Filter = "PDF|*.pdf", FileName = fatura.FaturaNo + ".pdf" };
            if (dialog.ShowDialog() != DialogResult.OK) return;
            FaturaPdf.Yaz(fatura, dialog.FileName);
            Ui.Bilgi("PDF kaydedildi.");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task SilAsync()
    {
        if (_secili is null || !Ui.Onay("Seçili fatura silinsin mi?")) return;
        try
        {
            await Program.Services.GetRequiredService<IFaturaService>().DeleteAsync(_secili.Value);
            await YukleAsync();
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }
}

internal sealed class RaporPanel : XtraUserControl
{
    public RaporPanel()
    {
        var grid = Ui.Grid(out var view);
        var ozet = new LabelControl { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical, Padding = new Padding(0, 0, 0, 8) };
        var bas = new DateEdit { Dock = DockStyle.Left, Width = 140, DateTime = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1) };
        var bit = new DateEdit { Dock = DockStyle.Left, Width = 140, DateTime = DateTime.Today };
        var yenile = new SimpleButton { Text = "Yenile", Dock = DockStyle.Left, Width = 90 };
        var ust = new PanelControl { Dock = DockStyle.Top, Height = 44 };
        ust.Controls.Add(yenile);
        ust.Controls.Add(bit);
        ust.Controls.Add(bas);
        Controls.Add(grid);
        Controls.Add(ozet);
        Controls.Add(ust);

        async Task Yukle()
        {
            try
            {
                var rapor = await Program.Services.GetRequiredService<IRaporService>()
                    .GetSatisRaporuAsync(bas.DateTime.Date, bit.DateTime.Date);
                ozet.Text =
                    $"Sipariş: {rapor.SiparisAdedi} / {rapor.SiparisCiro:N2} TL    " +
                    $"Fatura: {rapor.FaturaAdedi} / {rapor.FaturaCiro:N2} TL    " +
                    $"Tahsil: {rapor.TahsilEdilen:N2} TL    Bekleyen: {rapor.BekleyenTahsilat:N2} TL";
                grid.DataSource = rapor.EnCokSatanlar.Select(x => new
                {
                    Urun = x.UrunAdi,
                    x.Miktar,
                    x.Tutar
                }).ToList();
                Ui.Bitir(view);
            }
            catch (Exception ex) { Ui.Hata(ex); }
        }

        yenile.Click += async (_, _) => await Yukle();
        Load += async (_, _) => await Yukle();
    }
}

internal sealed class YapayZekaPanel : XtraUserControl
{
    public YapayZekaPanel()
    {
        var grid = Ui.Grid(out var view);
        var aciklama = new LabelControl
        {
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new Padding(0, 0, 0, 8),
            Text = "ML.NET, son 60 günün satışından önümüzdeki haftanın miktarını tahmin eder. Geçmiş kısa ise günlük ortalama kullanılır."
        };
        var dugme = new SimpleButton { Text = "Tahmini yenile", Dock = DockStyle.Top, Height = 34 };
        Controls.Add(grid);
        Controls.Add(dugme);
        Controls.Add(aciklama);

        async Task Yukle()
        {
            try
            {
                dugme.Enabled = false;
                var satirlar = await Program.Services.GetRequiredService<ISatisTahminService>().TahminEtAsync();
                grid.DataSource = satirlar.ToList();
                Ui.Bitir(view);
            }
            catch (Exception ex) { Ui.Hata(ex); }
            finally { dugme.Enabled = true; }
        }

        dugme.Click += async (_, _) => await Yukle();
        Load += async (_, _) => await Yukle();
    }
}

internal sealed class KullaniciPanel : XtraUserControl
{
    private readonly Kullanici _aktor;
    private readonly GridView _view;
    private readonly DevExpress.XtraGrid.GridControl _grid;
    private readonly TextEdit _ad = Ui.Metin();
    private readonly TextEdit _adSoyad = Ui.Metin();
    private readonly ComboBoxEdit _rol = new() { Dock = DockStyle.Top };
    private readonly CheckEdit _aktif = new() { Text = "Aktif", Dock = DockStyle.Top, Checked = true };
    private readonly TextEdit _sifre = Ui.Metin();
    private readonly TextEdit _mevcutSifre = Ui.Metin();
    private int? _secili;

    public KullaniciPanel(Kullanici aktor)
    {
        _aktor = aktor;
        _grid = Ui.Grid(out _view);
        _sifre.Properties.UseSystemPasswordChar = true;
        _mevcutSifre.Properties.UseSystemPasswordChar = true;
        _rol.Properties.Items.AddRange(new[] { "Kullanıcı", "Yönetici" });
        _rol.Text = "Kullanıcı";

        var sag = new PanelControl { Dock = DockStyle.Right, Width = 300, Padding = new Padding(10), AutoScroll = true };
        var kaydet = Ui.Dugme("Kaydet");
        var sil = Ui.Dugme("Sil");
        kaydet.Click += async (_, _) => await KaydetAsync();
        sil.Click += async (_, _) => await SilAsync();
        sag.Controls.Add(sil);
        sag.Controls.Add(kaydet);
        sag.Controls.Add(_sifre);
        sag.Controls.Add(Ui.Etiket("Yeni şifre"));
        sag.Controls.Add(_mevcutSifre);
        sag.Controls.Add(Ui.Etiket("Mevcut şifre (kendi hesabınız için)"));
        sag.Controls.Add(_aktif);
        sag.Controls.Add(_rol);
        sag.Controls.Add(Ui.Etiket("Rol"));
        sag.Controls.Add(_adSoyad);
        sag.Controls.Add(Ui.Etiket("Ad soyad"));
        sag.Controls.Add(_ad);
        sag.Controls.Add(Ui.Etiket("Kullanıcı adı"));

        if (_aktor.Rol != KullaniciRol.Admin)
        {
            _ad.Enabled = false;
            _rol.Enabled = false;
            _aktif.Enabled = false;
            sil.Enabled = false;
        }

        _view.FocusedRowChanged += (_, _) =>
        {
            if (!Ui.Kimlik(_view.GetFocusedRowCellValue("Id"), out var id)) return;
            _secili = id;
            _ad.Text = _view.GetFocusedRowCellValue("KullaniciAdi")?.ToString();
            _adSoyad.Text = _view.GetFocusedRowCellValue("AdSoyad")?.ToString();
            _rol.Text = _view.GetFocusedRowCellValue("Rol")?.ToString() ?? "Kullanıcı";
            _aktif.Checked = _view.GetFocusedRowCellValue("Aktif") is true;
        };
        Controls.Add(_grid);
        Controls.Add(sag);
        Load += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync()
    {
        try
        {
            var list = await Program.Services.GetRequiredService<IKullaniciService>().SearchAsync(null, _aktor.Id);
            _grid.DataSource = list.Select(x => new { x.Id, x.KullaniciAdi, x.AdSoyad, Rol = Ui.RolYazi(x.Rol), x.Aktif }).ToList();
            Ui.Bitir(_view);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task KaydetAsync()
    {
        try
        {
            var service = Program.Services.GetRequiredService<IKullaniciService>();
            if (_secili is null)
            {
                if (_aktor.Rol != KullaniciRol.Admin)
                {
                    Ui.Bilgi("Yeni kullanıcıyı yalnız yönetici ekler.");
                    return;
                }

                await service.CreateAsync(_ad.Text, _sifre.Text, _adSoyad.Text, Ui.RolOku(_rol.Text), _aktor.Id);
            }
            else
            {
                await service.UpdateAsync(_secili.Value, _ad.Text, _adSoyad.Text, Ui.RolOku(_rol.Text), _aktif.Checked, _aktor.Id);
                if (!string.IsNullOrWhiteSpace(_sifre.Text))
                {
                    var mevcut = _secili.Value == _aktor.Id ? _mevcutSifre.Text : null;
                    await service.ChangePasswordAsync(_secili.Value, _sifre.Text, mevcut, _aktor.Id);
                }
            }

            _sifre.Text = "";
            _mevcutSifre.Text = "";
            await YukleAsync();
            Ui.Bilgi("Kullanıcı kaydedildi.");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task SilAsync()
    {
        if (_secili is null || !Ui.Onay("Seçili kullanıcı silinsin mi?")) return;
        try
        {
            await Program.Services.GetRequiredService<IKullaniciService>().DeleteAsync(_secili.Value, _aktor.Id);
            await YukleAsync();
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }
}

internal sealed class YedekPanel : XtraUserControl
{
    private readonly Kullanici _kullanici;
    private readonly LabelControl _bilgi = new() { Dock = DockStyle.Top, AutoSizeMode = LabelAutoSizeMode.Vertical };

    public YedekPanel(Kullanici kullanici)
    {
        _kullanici = kullanici;
        var yedek = Ui.Dugme("Yedek al");
        var geri = Ui.Dugme("Yedekten yükle");
        geri.Enabled = kullanici.Rol == KullaniciRol.Admin;
        yedek.Click += async (_, _) => await YedekAsync();
        geri.Click += async (_, _) => await GeriAsync();
        Controls.Add(geri);
        Controls.Add(yedek);
        Controls.Add(_bilgi);
        Load += (_, _) => Yaz();
    }

    private void Yaz()
    {
        var bilgi = Program.Services.GetRequiredService<IYedekService>().GetBilgi();
        _bilgi.Text = $"Dosya: {bilgi.Yol}{Environment.NewLine}Boyut: {bilgi.Boyut / 1024.0:N1} KB{Environment.NewLine}Son değişiklik: {bilgi.SonDegisiklik:dd.MM.yyyy HH:mm}";
    }

    private async Task YedekAsync()
    {
        using var dialog = new SaveFileDialog { Filter = "SQLite|*.db", FileName = "fatura-yedek.db" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        try
        {
            await Program.Services.GetRequiredService<IYedekService>().YedekAlAsync(dialog.FileName);
            Ui.Bilgi("Yedek alındı.");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task GeriAsync()
    {
        using var dialog = new OpenFileDialog { Filter = "SQLite|*.db" };
        if (dialog.ShowDialog() != DialogResult.OK) return;
        if (!Ui.Onay("Yedek mevcut verinin üzerine yazılacak. Devam edilsin mi?")) return;
        try
        {
            await Program.Services.GetRequiredService<IYedekService>().GeriYukleAsync(dialog.FileName);
            Ui.Bilgi("Geri yükleme bitti. Uygulama kapanacak.");
            Application.Exit();
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }
}
