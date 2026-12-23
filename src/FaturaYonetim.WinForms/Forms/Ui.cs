using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using FaturaYonetim.Core.Enums;

namespace FaturaYonetim.WinForms.Forms;

internal static class Ui
{
    public static readonly Color Lacivert = Color.Black;
    public static readonly Color Teal = Color.FromArgb(46, 160, 176);
    public static readonly Color Zemin = Color.Black;
    public static readonly Color Cizgi = Color.FromArgb(48, 48, 48);
    public static readonly Color Yazi = Color.White;
    public static readonly Color Soluk = Color.FromArgb(176, 176, 176);
    public static readonly Color KartZemin = Color.FromArgb(18, 18, 18);

    private static readonly Dictionary<string, string> Basliklar = new()
    {
        ["Id"] = "No",
        ["Ad"] = "Ad",
        ["Unvan"] = "Ünvan",
        ["Telefon"] = "Telefon",
        ["Email"] = "E-posta",
        ["VergiNo"] = "Vergi no",
        ["VergiDairesi"] = "Vergi dairesi",
        ["UrunAdi"] = "Ürün",
        ["Urun"] = "Ürün",
        ["Birim"] = "Birim",
        ["BirimFiyat"] = "Birim fiyat",
        ["Kdv"] = "KDV %",
        ["StokMiktari"] = "Stok",
        ["Kritik"] = "Kritik seviye",
        ["KritikSeviye"] = "Kritik seviye",
        ["Durum"] = "Durum",
        ["Musteri"] = "Müşteri",
        ["Tarih"] = "Tarih",
        ["Teslim"] = "Teslim",
        ["ToplamTutar"] = "Tutar",
        ["FaturaNo"] = "Fatura no",
        ["Odeme"] = "Ödeme",
        ["GenelToplam"] = "Genel toplam",
        ["UrunId"] = "Ürün no",
        ["Miktar"] = "Miktar",
        ["Tutar"] = "Tutar",
        ["MevcutStok"] = "Stok",
        ["SonOtuzGunSatis"] = "Son 30 gün",
        ["TahminiHaftalikSatis"] = "Haftalık tahmin",
        ["Yontem"] = "Yöntem",
        ["Oneri"] = "Öneri",
        ["KullaniciAdi"] = "Kullanıcı adı",
        ["AdSoyad"] = "Ad soyad",
        ["Rol"] = "Rol",
        ["Aktif"] = "Aktif",
        ["Baslik"] = "Kayıt",
        ["Alt"] = "Açıklama"
    };

    private static readonly HashSet<string> ParaAlanlari =
    [
        "BirimFiyat", "ToplamTutar", "GenelToplam", "Tutar"
    ];

    public static string SiparisDurumYazi(SiparisDurumu durum) => durum switch
    {
        SiparisDurumu.Onaylandi => "Onaylandı",
        SiparisDurumu.Tamamlandi => "Tamamlandı",
        SiparisDurumu.Iptal => "İptal",
        _ => "Beklemede"
    };

    public static SiparisDurumu SiparisDurumOku(string text) => text switch
    {
        "Onaylandı" or "Onaylandi" => SiparisDurumu.Onaylandi,
        "Kargoda" => SiparisDurumu.Kargoda,
        "Tamamlandı" or "Tamamlandi" => SiparisDurumu.Tamamlandi,
        "İptal" or "Iptal" => SiparisDurumu.Iptal,
        _ => SiparisDurumu.Beklemede
    };

    public static string OdemeYazi(OdemeDurumu durum) => durum switch
    {
        OdemeDurumu.Kismi => "Kısmi",
        OdemeDurumu.Odendi => "Ödendi",
        _ => "Bekliyor"
    };

    public static OdemeDurumu OdemeOku(string text) => text switch
    {
        "Kısmi" or "Kismi" => OdemeDurumu.Kismi,
        "Ödendi" or "Odendi" => OdemeDurumu.Odendi,
        _ => OdemeDurumu.Bekliyor
    };

    public static string RolYazi(KullaniciRol rol) =>
        rol == KullaniciRol.Admin ? "Yönetici" : "Kullanıcı";

    public static KullaniciRol RolOku(string text) =>
        text is "Yönetici" or "Admin" ? KullaniciRol.Admin : KullaniciRol.Kullanici;

    public static void Hata(Exception ex)
    {
        var mesaj = ex is InvalidOperationException or ArgumentException
            ? ex.Message
            : ex.InnerException?.Message ?? ex.Message;

        if (mesaj.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase) ||
            mesaj.Contains("constraint", StringComparison.OrdinalIgnoreCase))
        {
            mesaj = "Bu kayıt başka bir işlemde kullanıldığı için silinemedi veya kaydedilemedi.";
        }

        XtraMessageBox.Show(mesaj, "Uyarı", MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    public static void Bilgi(string mesaj) =>
        XtraMessageBox.Show(mesaj, "Bilgi", MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Onay(string mesaj) =>
        XtraMessageBox.Show(mesaj, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    public static GridControl Grid(out GridView view)
    {
        var grid = new GridControl { Dock = DockStyle.Fill };
        view = new GridView(grid);
        grid.MainView = view;
        grid.ViewCollection.Add(view);
        view.OptionsBehavior.Editable = false;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ColumnAutoWidth = true;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.RowHeight = 28;
        view.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9, FontStyle.Bold);
        view.Appearance.HeaderPanel.ForeColor = Teal;
        view.Appearance.HeaderPanel.BackColor = KartZemin;
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.HeaderPanel.Options.UseForeColor = true;
        view.Appearance.HeaderPanel.Options.UseBackColor = true;
        view.Appearance.Row.Font = new Font("Segoe UI", 9);
        view.Appearance.Row.ForeColor = Yazi;
        view.Appearance.Row.BackColor = Zemin;
        view.Appearance.Row.Options.UseFont = true;
        view.Appearance.Row.Options.UseForeColor = true;
        view.Appearance.Row.Options.UseBackColor = true;
        view.Appearance.Empty.BackColor = Zemin;
        view.Appearance.Empty.Options.UseBackColor = true;
        view.Appearance.EvenRow.BackColor = Color.FromArgb(22, 22, 22);
        view.Appearance.EvenRow.ForeColor = Yazi;
        view.Appearance.EvenRow.Options.UseBackColor = true;
        view.Appearance.EvenRow.Options.UseForeColor = true;
        view.Appearance.FocusedRow.BackColor = Color.FromArgb(26, 90, 104);
        view.Appearance.FocusedRow.ForeColor = Color.White;
        view.Appearance.FocusedRow.Options.UseBackColor = true;
        view.Appearance.FocusedRow.Options.UseForeColor = true;
        return grid;
    }

    public static void Bitir(GridView view)
    {
        foreach (DevExpress.XtraGrid.Columns.GridColumn kolon in view.Columns)
        {
            if (Basliklar.TryGetValue(kolon.FieldName, out var baslik))
            {
                kolon.Caption = baslik;
            }

            if (ParaAlanlari.Contains(kolon.FieldName))
            {
                kolon.DisplayFormat.FormatType = FormatType.Numeric;
                kolon.DisplayFormat.FormatString = "N2";
            }
        }

        view.BestFitColumns();
    }

    public static PanelControl Kart(string baslik, string deger, Color vurgu)
    {
        var kart = new PanelControl
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 12, 0),
            Padding = new Padding(16, 12, 16, 12)
        };
        kart.Appearance.BackColor = KartZemin;
        kart.Appearance.Options.UseBackColor = true;
        var degerEtiket = new LabelControl
        {
            Text = deger,
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None
        };
        degerEtiket.Appearance.Font = new Font("Segoe UI", 16, FontStyle.Bold);
        degerEtiket.Appearance.ForeColor = vurgu;
        degerEtiket.Appearance.Options.UseFont = true;
        degerEtiket.Appearance.Options.UseForeColor = true;
        var baslikEtiket = new LabelControl
        {
            Text = baslik,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical
        };
        baslikEtiket.Appearance.Font = new Font("Segoe UI", 9);
        baslikEtiket.Appearance.ForeColor = Soluk;
        baslikEtiket.Appearance.Options.UseFont = true;
        baslikEtiket.Appearance.Options.UseForeColor = true;
        kart.Controls.Add(degerEtiket);
        kart.Controls.Add(baslikEtiket);
        kart.Tag = degerEtiket;
        return kart;
    }

    public static void KartYaz(PanelControl kart, string deger)
    {
        if (kart.Tag is LabelControl etiket)
        {
            etiket.Text = deger;
        }
    }

    public static LabelControl Bolum(string text)
    {
        var etiket = new LabelControl
        {
            Text = text,
            Dock = DockStyle.Top,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Padding = new Padding(0, 0, 0, 8)
        };
        etiket.Appearance.Font = new Font("Segoe UI", 11, FontStyle.Bold);
        etiket.Appearance.ForeColor = Yazi;
        etiket.Appearance.Options.UseFont = true;
        etiket.Appearance.Options.UseForeColor = true;
        return etiket;
    }

    public static LabelControl Etiket(string text)
    {
        var etiket = new LabelControl
        {
            Text = text,
            AutoSizeMode = LabelAutoSizeMode.Vertical,
            Dock = DockStyle.Top,
            Padding = new Padding(0, 8, 0, 2)
        };
        etiket.Appearance.ForeColor = Soluk;
        etiket.Appearance.Options.UseForeColor = true;
        return etiket;
    }

    public static TextEdit Metin() => new() { Dock = DockStyle.Top, Height = 30 };

    public static void Liste(LookUpEdit kutu, object kaynak, string gorunen, string baslik, string bosMetin)
    {
        kutu.Properties.DataSource = kaynak;
        kutu.Properties.DisplayMember = gorunen;
        kutu.Properties.ValueMember = "Id";
        kutu.Properties.NullText = bosMetin;
        kutu.Properties.ShowHeader = false;
        kutu.Properties.ShowFooter = false;
        kutu.Properties.Columns.Clear();
        kutu.Properties.Columns.Add(new LookUpColumnInfo(gorunen, baslik));
        kutu.Properties.BestFitMode = BestFitMode.BestFitResizePopup;
    }

    public static bool Kimlik(object? deger, out int id)
    {
        switch (deger)
        {
            case int sayi:
                id = sayi;
                return true;
            case long uzun:
                id = (int)uzun;
                return true;
            case short kisa:
                id = kisa;
                return true;
            default:
                return int.TryParse(deger?.ToString(), out id);
        }
    }

    public static SimpleButton Dugme(string text) => new()
    {
        Text = text,
        Height = 34,
        Dock = DockStyle.Top,
        Margin = new Padding(0, 6, 0, 0)
    };

    public static void Birincil(SimpleButton dugme)
    {
        dugme.Appearance.BackColor = Teal;
        dugme.Appearance.ForeColor = Color.White;
        dugme.Appearance.Options.UseBackColor = true;
        dugme.Appearance.Options.UseForeColor = true;
    }
}
