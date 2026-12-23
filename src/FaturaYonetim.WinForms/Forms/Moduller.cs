using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Core.Rules;
using FaturaYonetim.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaYonetim.WinForms.Forms;

internal sealed class AnaSayfaPanel : XtraUserControl
{
    public AnaSayfaPanel()
    {
        BackColor = Ui.Zemin;
        var kartlar = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 108,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(0, 0, 0, 12),
            BackColor = Ui.Zemin
        };
        for (var i = 0; i < 4; i++)
        {
            kartlar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }

        var ciro = Ui.Kart("Bugünkü ciro", "—", Ui.Teal);
        var tahsilat = Ui.Kart("Bekleyen tahsilat", "—", Color.FromArgb(166, 92, 42));
        var acik = Ui.Kart("Açık sipariş", "—", Color.White);
        var kritik = Ui.Kart("Kritik stok", "—", Color.FromArgb(153, 61, 61));
        kartlar.Controls.Add(ciro, 0, 0);
        kartlar.Controls.Add(tahsilat, 1, 0);
        kartlar.Controls.Add(acik, 2, 0);
        kartlar.Controls.Add(kritik, 3, 0);

        var alt = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Ui.Zemin };
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        alt.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));

        var siparisGrid = Ui.Grid(out var siparisView);
        var stokGrid = Ui.Grid(out var stokView);
        var sol = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12), Margin = new Padding(0, 0, 12, 0) };
        var sag = new PanelControl { Dock = DockStyle.Fill, Padding = new Padding(12) };
        sol.Controls.Add(siparisGrid);
        sol.Controls.Add(Ui.Bolum("Son siparişler"));
        sag.Controls.Add(stokGrid);
        sag.Controls.Add(Ui.Bolum("Kritik stok"));
        alt.Controls.Add(sol, 0, 0);
        alt.Controls.Add(sag, 1, 0);

        Controls.Add(alt);
        Controls.Add(kartlar);
        Load += async (_, _) =>
        {
            try
            {
                var data = await Program.Services.GetRequiredService<IRaporService>().GetDashboardAsync();
                Ui.KartYaz(ciro, data.BugunCiro.ToString("N2") + " TL");
                Ui.KartYaz(tahsilat, data.BekleyenFaturaTutari.ToString("N2") + " TL");
                Ui.KartYaz(acik, data.AcikSiparisAdedi.ToString());
                Ui.KartYaz(kritik, data.KritikStokAdedi.ToString());
                siparisGrid.DataSource = data.SonSiparisler.Select(x => new
                {
                    x.Baslik,
                    x.Alt,
                    Tarih = x.Tarih.ToString("dd.MM.yyyy"),
                    x.Tutar,
                    x.Durum
                }).ToList();
                stokGrid.DataSource = data.KritikStoklar.ToList();
                Ui.Bitir(siparisView);
                Ui.Bitir(stokView);
            }
            catch (Exception ex) { Ui.Hata(ex); }
        };
    }
}

internal sealed class MusteriPanel : XtraUserControl
{
    private readonly GridView _view;
    private readonly DevExpress.XtraGrid.GridControl _grid;
    private readonly TextEdit _ara = Ui.Metin();
    private readonly TextEdit _ad = Ui.Metin();
    private readonly TextEdit _unvan = Ui.Metin();
    private readonly TextEdit _tel = Ui.Metin();
    private readonly TextEdit _email = Ui.Metin();
    private readonly TextEdit _vergiNo = Ui.Metin();
    private readonly TextEdit _vergiDairesi = Ui.Metin();
    private readonly MemoEdit _adres = new() { Dock = DockStyle.Top, Height = 60 };
    private int? _secili;

    public MusteriPanel()
    {
        _grid = Ui.Grid(out _view);
        var sag = new PanelControl { Dock = DockStyle.Right, Width = 320, Padding = new Padding(10), AutoScroll = true };
        var kaydet = Ui.Dugme("Kaydet");
        var sil = Ui.Dugme("Sil");
        var yeni = Ui.Dugme("Yeni");
        kaydet.Click += async (_, _) => await KaydetAsync();
        sil.Click += async (_, _) => await SilAsync();
        yeni.Click += (_, _) => Temizle();
        sag.Controls.Add(sil);
        sag.Controls.Add(kaydet);
        sag.Controls.Add(yeni);
        sag.Controls.Add(_adres);
        sag.Controls.Add(Ui.Etiket("Adres"));
        sag.Controls.Add(_vergiDairesi);
        sag.Controls.Add(Ui.Etiket("Vergi dairesi"));
        sag.Controls.Add(_vergiNo);
        sag.Controls.Add(Ui.Etiket("Vergi no"));
        sag.Controls.Add(_email);
        sag.Controls.Add(Ui.Etiket("E-posta"));
        sag.Controls.Add(_tel);
        sag.Controls.Add(Ui.Etiket("Telefon"));
        sag.Controls.Add(_unvan);
        sag.Controls.Add(Ui.Etiket("Soyad / ünvan *"));
        sag.Controls.Add(_ad);
        sag.Controls.Add(Ui.Etiket("Ad *"));

        var ust = new PanelControl { Dock = DockStyle.Top, Height = 44, Padding = new Padding(0, 0, 8, 8) };
        _ara.Dock = DockStyle.Fill;
        _ara.Properties.NullValuePrompt = "Ad, telefon, e-posta veya vergi no";
        var araBtn = new SimpleButton { Text = "Ara", Dock = DockStyle.Right, Width = 80 };
        araBtn.Click += async (_, _) => await YukleAsync();
        ust.Controls.Add(_ara);
        ust.Controls.Add(araBtn);

        _view.FocusedRowChanged += (_, _) => Sec();
        Controls.Add(_grid);
        Controls.Add(sag);
        Controls.Add(ust);
        Load += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync()
    {
        try
        {
            var list = await Program.Services.GetRequiredService<IMusteriService>().SearchAsync(_ara.Text);
            _grid.DataSource = list.Select(x => new
            {
                x.Id,
                x.Ad,
                Unvan = x.SoyadUnvan,
                Telefon = x.TelNo,
                x.Email,
                x.VergiNo,
                x.VergiDairesi
            }).ToList();
            Ui.Bitir(_view);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Sec()
    {
        if (!Ui.Kimlik(_view.GetFocusedRowCellValue("Id"), out var id)) return;
        _secili = id;
        _ = DoldurAsync(id);
    }

    private async Task DoldurAsync(int id)
    {
        var m = await Program.Services.GetRequiredService<IMusteriService>().GetByIdAsync(id);
        if (m is null) return;
        _ad.Text = m.Ad;
        _unvan.Text = m.SoyadUnvan;
        _tel.Text = m.TelNo;
        _email.Text = m.Email;
        _vergiNo.Text = m.VergiNo;
        _vergiDairesi.Text = m.VergiDairesi;
        _adres.Text = m.Adres;
    }

    private void Temizle()
    {
        _secili = null;
        _ad.Text = _unvan.Text = _tel.Text = _email.Text = _vergiNo.Text = _vergiDairesi.Text = _adres.Text = "";
    }

    private async Task KaydetAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_ad.Text) || string.IsNullOrWhiteSpace(_unvan.Text))
            {
                Ui.Bilgi("Ad ve soyad / ünvan zorunludur.");
                return;
            }

            var service = Program.Services.GetRequiredService<IMusteriService>();
            var kayit = new Musteri
            {
                Id = _secili ?? 0,
                Ad = _ad.Text.Trim(),
                SoyadUnvan = _unvan.Text.Trim(),
                TelNo = _tel.Text.Trim(),
                Email = _email.Text.Trim(),
                VergiNo = _vergiNo.Text.Trim(),
                VergiDairesi = _vergiDairesi.Text.Trim(),
                Adres = _adres.Text.Trim()
            };
            if (_secili is null) await service.AddAsync(kayit);
            else await service.UpdateAsync(kayit);
            await YukleAsync();
            Ui.Bilgi("Müşteri kaydedildi.");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task SilAsync()
    {
        if (_secili is null || !Ui.Onay("Seçili müşteri silinsin mi?")) return;
        try
        {
            await Program.Services.GetRequiredService<IMusteriService>().DeleteAsync(_secili.Value);
            Temizle();
            await YukleAsync();
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }
}

internal sealed class UrunPanel : XtraUserControl
{
    private readonly GridView _view;
    private readonly DevExpress.XtraGrid.GridControl _grid;
    private readonly TextEdit _ara = Ui.Metin();
    private readonly TextEdit _ad = Ui.Metin();
    private readonly ComboBoxEdit _birim = new() { Dock = DockStyle.Top };
    private readonly TextEdit _fiyat = Ui.Metin();
    private readonly ComboBoxEdit _kdv = new() { Dock = DockStyle.Top };
    private readonly TextEdit _stok = Ui.Metin();
    private readonly TextEdit _kritik = Ui.Metin();
    private int? _secili;

    public UrunPanel()
    {
        _grid = Ui.Grid(out _view);
        _birim.Properties.Items.AddRange(new[] { "Adet", "Kg", "Lt", "Paket", "Kutu", "Metre" });
        _birim.Text = "Adet";
        _kdv.Properties.Items.AddRange(new object[] { 0, 1, 10, 20 });
        _kdv.Text = "20";
        _kritik.Text = "5";

        var sag = new PanelControl { Dock = DockStyle.Right, Width = 300, Padding = new Padding(10), AutoScroll = true };
        var kaydet = Ui.Dugme("Kaydet");
        var sil = Ui.Dugme("Sil");
        var yeni = Ui.Dugme("Yeni");
        kaydet.Click += async (_, _) => await KaydetAsync();
        sil.Click += async (_, _) => await SilAsync();
        yeni.Click += (_, _) => Temizle();
        sag.Controls.Add(sil);
        sag.Controls.Add(kaydet);
        sag.Controls.Add(yeni);
        sag.Controls.Add(_kritik);
        sag.Controls.Add(Ui.Etiket("Kritik stok"));
        sag.Controls.Add(_stok);
        sag.Controls.Add(Ui.Etiket("Stok *"));
        sag.Controls.Add(_kdv);
        sag.Controls.Add(Ui.Etiket("KDV %"));
        sag.Controls.Add(_fiyat);
        sag.Controls.Add(Ui.Etiket("Birim fiyat *"));
        sag.Controls.Add(_birim);
        sag.Controls.Add(Ui.Etiket("Birim"));
        sag.Controls.Add(_ad);
        sag.Controls.Add(Ui.Etiket("Ürün adı *"));

        var ust = new PanelControl { Dock = DockStyle.Top, Height = 44 };
        _ara.Dock = DockStyle.Fill;
        var araBtn = new SimpleButton { Text = "Ara", Dock = DockStyle.Right, Width = 80 };
        araBtn.Click += async (_, _) => await YukleAsync();
        ust.Controls.Add(_ara);
        ust.Controls.Add(araBtn);
        _view.FocusedRowChanged += (_, _) => Sec();
        _view.RowStyle += (_, e) =>
        {
            if (e.RowHandle < 0) return;
            if (_view.GetRowCellValue(e.RowHandle, "Durum")?.ToString() == "Kritik")
            {
                e.Appearance.BackColor = Color.FromArgb(92, 64, 16);
                e.Appearance.ForeColor = Color.White;
                e.Appearance.Options.UseForeColor = true;
            }
        };
        Controls.Add(_grid);
        Controls.Add(sag);
        Controls.Add(ust);
        Load += async (_, _) => await YukleAsync();
    }

    private async Task YukleAsync()
    {
        try
        {
            var list = await Program.Services.GetRequiredService<IUrunService>().SearchAsync(_ara.Text);
            _grid.DataSource = list.Select(x => new
            {
                x.Id,
                x.UrunAdi,
                x.Birim,
                x.BirimFiyat,
                Kdv = x.KDVOrani,
                x.StokMiktari,
                Kritik = x.KritikStokSeviyesi,
                Durum = x.StokKritik ? "Kritik" : "Yeterli"
            }).ToList();
            Ui.Bitir(_view);
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private void Sec()
    {
        if (!Ui.Kimlik(_view.GetFocusedRowCellValue("Id"), out var id)) return;
        _secili = id;
        _ = DoldurAsync(id);
    }

    private async Task DoldurAsync(int id)
    {
        var u = await Program.Services.GetRequiredService<IUrunService>().GetByIdAsync(id);
        if (u is null) return;
        _ad.Text = u.UrunAdi;
        _birim.Text = u.Birim;
        _fiyat.Text = u.BirimFiyat.ToString("0.##");
        _kdv.Text = u.KDVOrani.ToString("0");
        _stok.Text = u.StokMiktari.ToString("0.###");
        _kritik.Text = u.KritikStokSeviyesi.ToString("0.###");
    }

    private void Temizle()
    {
        _secili = null;
        _ad.Text = _fiyat.Text = _stok.Text = "";
        _birim.Text = "Adet";
        _kdv.Text = "20";
        _kritik.Text = "5";
    }

    private async Task KaydetAsync()
    {
        try
        {
            if (string.IsNullOrWhiteSpace(_ad.Text) ||
                !decimal.TryParse(_fiyat.Text, out var fiyat) ||
                !decimal.TryParse(_stok.Text, out var stok) ||
                !decimal.TryParse(_kritik.Text, out var kritik) ||
                !decimal.TryParse(_kdv.Text, out var kdv))
            {
                Ui.Bilgi("Ürün adı, fiyat, stok, kritik seviye ve KDV sayı olarak girilmelidir.");
                return;
            }

            var urun = new Urun
            {
                Id = _secili ?? 0,
                UrunAdi = _ad.Text.Trim(),
                Birim = string.IsNullOrWhiteSpace(_birim.Text) ? "Adet" : _birim.Text.Trim(),
                BirimFiyat = fiyat,
                StokMiktari = stok,
                KritikStokSeviyesi = kritik,
                KDVOrani = kdv
            };
            var service = Program.Services.GetRequiredService<IUrunService>();
            if (_secili is null) await service.AddAsync(urun);
            else await service.UpdateAsync(urun);
            await YukleAsync();
            Ui.Bilgi("Ürün kaydedildi.");
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }

    private async Task SilAsync()
    {
        if (_secili is null || !Ui.Onay("Seçili ürün silinsin mi?")) return;
        try
        {
            await Program.Services.GetRequiredService<IUrunService>().DeleteAsync(_secili.Value);
            Temizle();
            await YukleAsync();
        }
        catch (Exception ex) { Ui.Hata(ex); }
    }
}
