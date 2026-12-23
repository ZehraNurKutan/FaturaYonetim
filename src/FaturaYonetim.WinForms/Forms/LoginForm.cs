using DevExpress.XtraEditors;
using FaturaYonetim.Core.Models;
using FaturaYonetim.Services.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace FaturaYonetim.WinForms.Forms;

internal sealed class LoginForm : XtraForm
{
    private readonly TextEdit _kullanici = new();
    private readonly TextEdit _sifre = new();

    public Kullanici? Kullanici { get; private set; }

    public LoginForm()
    {
        Text = "Fatura / Sipariş Yönetimi";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(860, 480);
        BackColor = Color.White;

        var sol = new Panel { Dock = DockStyle.Left, Width = 340, BackColor = Ui.Lacivert, Padding = new Padding(36) };
        var marka = new Label
        {
            Text = "FATURA\nYÖNETİMİ",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 26, FontStyle.Bold),
            AutoSize = true,
            Location = new Point(36, 120)
        };
        var aciklama = new Label
        {
            Text = "Müşteri, stok, sipariş ve fatura" + Environment.NewLine + "kaydı tek ekranda.",
            ForeColor = Color.FromArgb(196, 214, 218),
            Font = new Font("Segoe UI", 11),
            AutoSize = true,
            Location = new Point(38, 230)
        };
        var alt = new Label
        {
            Text = "Dönem projesi",
            ForeColor = Color.FromArgb(150, 176, 182),
            Font = new Font("Segoe UI", 8.5f),
            AutoSize = true,
            Location = new Point(38, 420)
        };
        sol.Controls.Add(marka);
        sol.Controls.Add(aciklama);
        sol.Controls.Add(alt);

        var sag = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(48, 56, 48, 32) };
        var baslik = new Label
        {
            Text = "Oturum açın",
            Font = new Font("Segoe UI", 20, FontStyle.Bold),
            ForeColor = Ui.Lacivert,
            AutoSize = true,
            Location = new Point(48, 56)
        };
        var altBaslik = new Label
        {
            Text = "Devam etmek için hesabınızla giriş yapın.",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Ui.Soluk,
            AutoSize = true,
            Location = new Point(50, 98)
        };
        var kullaniciEtiket = AlanEtiketi("Kullanıcı adı", 150);
        _kullanici.Location = new Point(48, 174);
        _kullanici.Size = new Size(420, 32);
        var sifreEtiket = AlanEtiketi("Şifre", 222);
        _sifre.Location = new Point(48, 246);
        _sifre.Size = new Size(420, 32);
        _sifre.Properties.UseSystemPasswordChar = true;
        var giris = new SimpleButton
        {
            Text = "Giriş yap",
            Location = new Point(48, 310),
            Size = new Size(420, 40)
        };
        Ui.Birincil(giris);
        giris.Click += async (_, _) => await GirisAsync();
        var ipucu = new Label
        {
            Text = "İlk kurulum hesabı: admin / admin",
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Ui.Soluk,
            AutoSize = true,
            Location = new Point(50, 366)
        };

        sag.Controls.Add(baslik);
        sag.Controls.Add(altBaslik);
        sag.Controls.Add(kullaniciEtiket);
        sag.Controls.Add(_kullanici);
        sag.Controls.Add(sifreEtiket);
        sag.Controls.Add(_sifre);
        sag.Controls.Add(giris);
        sag.Controls.Add(ipucu);

        Controls.Add(sag);
        Controls.Add(sol);
        AcceptButton = giris;
    }

    private static Label AlanEtiketi(string text, int y) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", 9),
        ForeColor = Ui.Soluk,
        AutoSize = true,
        Location = new Point(50, y)
    };

    private async Task GirisAsync()
    {
        try
        {
            var service = Program.Services.GetRequiredService<IKullaniciService>();
            var kullanici = await service.AuthenticateAsync(_kullanici.Text, _sifre.Text);
            if (kullanici is null)
            {
                XtraMessageBox.Show("Kullanıcı adı veya şifre hatalı.", "Giriş", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            Kullanici = kullanici;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            Ui.Hata(ex);
        }
    }
}
