using DevExpress.XtraEditors;
using FaturaYonetim.Core.Enums;
using FaturaYonetim.Core.Models;

namespace FaturaYonetim.WinForms.Forms;

internal sealed class MainForm : XtraForm
{
    private readonly Kullanici _kullanici;
    private readonly Panel _icerik = new() { Dock = DockStyle.Fill, Padding = new Padding(18), BackColor = Ui.Zemin };
    private readonly LabelControl _baslik = new();
    private readonly LabelControl _altBaslik = new();
    private readonly List<SimpleButton> _menu = [];

    public MainForm(Kullanici kullanici)
    {
        _kullanici = kullanici;
        Text = "Fatura / Sipariş Yönetimi";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1180, 740);
        BackColor = Ui.Zemin;

        var menu = new Panel { Dock = DockStyle.Left, Width = 236, BackColor = Ui.Lacivert, Padding = new Padding(14, 18, 14, 14) };
        var marka = new Label
        {
            Text = "Fatura Yönetimi",
            Dock = DockStyle.Top,
            Height = 34,
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 14, FontStyle.Bold)
        };
        var rol = new Label
        {
            Text = kullanici.AdSoyad + Environment.NewLine + (kullanici.Rol == KullaniciRol.Admin ? "Yönetici" : "Personel"),
            Dock = DockStyle.Top,
            Height = 42,
            ForeColor = Color.FromArgb(176, 198, 204),
            Font = new Font("Segoe UI", 8.5f)
        };

        var dugmeler = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            BackColor = Ui.Lacivert,
            Padding = new Padding(0, 8, 0, 0)
        };
        dugmeler.Controls.Add(MenuDugme("Ana sayfa", "Günün özeti", () => new AnaSayfaPanel()));
        dugmeler.Controls.Add(MenuDugme("Müşteriler", "Cari kartlar", () => new MusteriPanel()));
        dugmeler.Controls.Add(MenuDugme("Ürünler / Stok", "Fiyat ve stok", () => new UrunPanel()));
        dugmeler.Controls.Add(MenuDugme("Siparişler", "Satış kaydı", () => new SiparisPanel()));
        dugmeler.Controls.Add(MenuDugme("Faturalar", "Tahsilat ve PDF", () => new FaturaPanel()));
        dugmeler.Controls.Add(MenuDugme("Raporlar", "Dönem özeti", () => new RaporPanel()));
        dugmeler.Controls.Add(MenuDugme("Yapay zeka", "Satış tahmini", () => new YapayZekaPanel()));
        dugmeler.Controls.Add(MenuDugme(kullanici.Rol == KullaniciRol.Admin ? "Kullanıcılar" : "Hesabım", "Yetki ve şifre", () => new KullaniciPanel(_kullanici)));
        dugmeler.Controls.Add(MenuDugme("Yedek", "Veritabanı kopyası", () => new YedekPanel(_kullanici)));

        menu.Controls.Add(dugmeler);
        menu.Controls.Add(rol);
        menu.Controls.Add(marka);

        var ust = new Panel { Dock = DockStyle.Top, Height = 72, BackColor = Color.Black, Padding = new Padding(22, 12, 22, 8) };
        _baslik.Dock = DockStyle.Top;
        _baslik.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _baslik.Appearance.Font = new Font("Segoe UI", 16, FontStyle.Bold);
        _baslik.Appearance.ForeColor = Color.White;
        _baslik.Appearance.Options.UseFont = true;
        _baslik.Appearance.Options.UseForeColor = true;
        _altBaslik.Dock = DockStyle.Top;
        _altBaslik.AutoSizeMode = LabelAutoSizeMode.Vertical;
        _altBaslik.Appearance.Font = new Font("Segoe UI", 9);
        _altBaslik.Appearance.ForeColor = Ui.Soluk;
        _altBaslik.Appearance.Options.UseFont = true;
        _altBaslik.Appearance.Options.UseForeColor = true;
        ust.Controls.Add(_altBaslik);
        ust.Controls.Add(_baslik);

        var durum = new Panel { Dock = DockStyle.Bottom, Height = 28, BackColor = Color.Black };
        var durumYazi = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(16, 0, 0, 0),
            ForeColor = Ui.Soluk,
            Font = new Font("Segoe UI", 8.5f),
            Text = "SQLite  ·  " + DateTime.Now.ToString("dd MMMM yyyy")
        };
        durum.Controls.Add(durumYazi);

        Controls.Add(_icerik);
        Controls.Add(ust);
        Controls.Add(durum);
        Controls.Add(menu);
        Goster("Ana sayfa", "Günün sipariş, tahsilat ve stok özeti", new AnaSayfaPanel(), _menu[0]);
    }

    private SimpleButton MenuDugme(string text, string aciklama, Func<Control> fabrika)
    {
        var dugme = new SimpleButton
        {
            Text = text,
            Width = 204,
            Height = 40,
            Margin = new Padding(0, 0, 0, 6),
            Tag = aciklama
        };
        dugme.Appearance.Font = new Font("Segoe UI", 9.5f);
        dugme.Appearance.Options.UseFont = true;
        dugme.Click += (_, _) => Goster(text, aciklama, fabrika(), dugme);
        _menu.Add(dugme);
        return dugme;
    }

    private void Goster(string baslik, string aciklama, Control panel, SimpleButton secili)
    {
        _baslik.Text = baslik;
        _altBaslik.Text = aciklama;
        foreach (var dugme in _menu)
        {
            var aktif = dugme == secili;
            dugme.Appearance.BackColor = aktif ? Ui.Teal : Ui.Lacivert;
            dugme.Appearance.ForeColor = Color.White;
            dugme.Appearance.Options.UseBackColor = true;
            dugme.Appearance.Options.UseForeColor = true;
        }

        _icerik.Controls.Clear();
        panel.Dock = DockStyle.Fill;
        _icerik.Controls.Add(panel);
    }
}
