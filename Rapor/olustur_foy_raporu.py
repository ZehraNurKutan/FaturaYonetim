# -*- coding: utf-8 -*-
"""Dönem projesi föyündeki başlıklara göre Fatura Yönetimi raporunu üretir."""
import os
from docx import Document
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_LINE_SPACING
from docx.oxml import OxmlElement
from docx.oxml.ns import qn
from docx.shared import Cm, Pt, RGBColor

ROOT = os.path.dirname(os.path.abspath(__file__))
GORSEL = os.path.join(ROOT, "gorseller")
INK = RGBColor(28, 25, 22)
BRAND = RGBColor(26, 90, 104)


def set_run(run, size=12, bold=False, color=INK):
    run.font.name = "Calibri"
    run._element.rPr.rFonts.set(qn("w:eastAsia"), "Calibri")
    run.font.size = Pt(size)
    run.bold = bold
    run.font.color.rgb = color


def add_text(doc, text, size=12, bold=False, align="justify", before=0, after=8, color=INK):
    p = doc.add_paragraph()
    p.alignment = {
        "justify": WD_ALIGN_PARAGRAPH.JUSTIFY,
        "center": WD_ALIGN_PARAGRAPH.CENTER,
        "left": WD_ALIGN_PARAGRAPH.LEFT,
    }[align]
    p.paragraph_format.space_before = Pt(before)
    p.paragraph_format.space_after = Pt(after)
    p.paragraph_format.line_spacing_rule = WD_LINE_SPACING.SINGLE
    run = p.add_run(text)
    set_run(run, size, bold, color)
    return p


def add_h(doc, text, level=1):
    p = doc.add_paragraph()
    p.paragraph_format.space_before = Pt(14 if level == 1 else 10)
    p.paragraph_format.space_after = Pt(6)
    run = p.add_run(text)
    set_run(run, 16 if level == 1 else 13, True, BRAND)
    return p


def add_bullets(doc, items):
    for item in items:
        p = doc.add_paragraph(style="List Bullet")
        p.paragraph_format.space_after = Pt(3)
        run = p.add_run(item)
        set_run(run, 12)


def add_picture(doc, name, width=15.5):
    path = os.path.join(GORSEL, name)
    p = doc.add_paragraph()
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    p.paragraph_format.space_before = Pt(6)
    p.paragraph_format.space_after = Pt(2)
    p.add_run().add_picture(path, width=Cm(width))


def add_caption(doc, text):
    add_text(doc, text, size=10, align="center", before=0, after=10, color=RGBColor(90, 86, 80))


def shade(cell, hex_color):
    tc = cell._tc
    tcPr = tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), hex_color)
    shd.set(qn("w:val"), "clear")
    tcPr.append(shd)


def add_table(doc, headers, rows):
    table = doc.add_table(rows=1 + len(rows), cols=len(headers))
    table.style = "Table Grid"
    for i, header in enumerate(headers):
        cell = table.rows[0].cells[i]
        cell.text = ""
        run = cell.paragraphs[0].add_run(header)
        set_run(run, 11, True, RGBColor(255, 255, 255))
        shade(cell, "1A5A68")
    for r, row in enumerate(rows, 1):
        for c, value in enumerate(row):
            cell = table.rows[r].cells[c]
            cell.text = ""
            run = cell.paragraphs[0].add_run(value)
            set_run(run, 10)
            if r % 2 == 0:
                shade(cell, "E8F4F6")
    doc.add_paragraph()


def build():
    doc = Document()
    section = doc.sections[0]
    section.page_width = Cm(21)
    section.page_height = Cm(29.7)
    section.left_margin = Cm(2.2)
    section.right_margin = Cm(2.2)
    section.top_margin = Cm(2)
    section.bottom_margin = Cm(2)

    add_text(doc, "FIRAT ÜNİVERSİTESİ", 14, True, "center", after=2, color=BRAND)
    add_text(doc, "TEKNOLOJİ FAKÜLTESİ", 13, True, "center", after=2, color=BRAND)
    add_text(doc, "Yazılım Mühendisliği", 12, False, "center", after=2)
    add_text(doc, "Nesne Tabanlı Programlama", 12, False, "center", after=18)
    add_text(doc, "DÖNEM PROJESİ RAPORU", 20, True, "center", before=24, after=12, color=BRAND)
    add_text(doc, "Fatura / Sipariş Yönetimi", 16, True, "center", after=24)
    add_text(doc, "Zehra Nur KUTAN", 13, True, "center", after=2)
    add_text(doc, "235541117", 12, False, "center", after=2)
    add_text(doc, "Aralık 2026", 12, False, "center", after=2)

    doc.add_page_break()

    add_h(doc, "1. Özet ve projenin amacı")
    add_text(doc, "Bu proje, küçük bir işletmenin müşteri, ürün, sipariş ve fatura kaydını tek bir masaüstü uygulamada tutmak için yazıldı. Amaç, nesne tabanlı programlama dersinde görülen sınıf, kapsülleme, kalıtım, arayüz ve katman ayrımını çalışan bir programda bir araya getirmektir.")
    add_text(doc, "Kullanıcı giriş yaptıktan sonra müşteri ve ürün kartı açar, sipariş kaydeder, siparişten fatura keser ve faturayı PDF olarak saklar. Stok, sipariş kaydı sırasında düşer. Yönetici ile personel ayrımı vardır. Yapay zeka ekranı, geçmiş satıştan önümüzdeki haftanın ürün miktarını tahmin eder ve stok yetmezse tedarik önerir.")
    add_text(doc, "Uygulama bireysel olarak geliştirildi. Teslim edilen arayüz Windows Forms ve DevExpress bileşenleriyle kuruludur. Veritabanı, kurulum istemeyen SQLite dosyasıdır.")

    add_h(doc, "2. Kullanılan teknolojiler")
    add_table(doc, ["Alan", "Seçim"], [
        ["Dil ve ortam", "C#, .NET 8, Visual Studio çözümü"],
        ["Arayüz", "Windows Forms, DevExpress WinForms 25.1.3"],
        ["DevExpress kontrolleri", "GridControl, TextEdit, LookUpEdit, ComboBoxEdit, DateEdit, SimpleButton, PanelControl, LabelControl"],
        ["Veritabanı", "SQLite"],
        ["Veri erişimi", "Entity Framework Core 8.0.11"],
        ["Yapay zeka", "ML.NET 4.0.2, SSA zaman serisi tahmini"],
        ["Belge", "QuestPDF ile fatura PDF çıktısı"],
        ["Sürüm kontrolü", "GitHub"],
    ])
    add_text(doc, "DevExpress paketleri NuGet üzerinden eklendi. Bu makinede lisans dosyası yoktur; derleme deneme uyarısı verir. Deneme süresi 27 Aralık 2026'da biter. Lisans anahtarı %AppData%\\DevExpress\\DevExpress_License.txt dosyasına konur.")
    add_text(doc, "Yapay zeka için bulut API kullanılmadı. Böylece rapora veya depoya API anahtarı yazılmaz. Model, uygulamanın kendi satış kayıtlarından öğrenir.")

    add_h(doc, "3. Veritabanı tasarımı")
    add_text(doc, "Veritabanı dosyası %LocalAppData%\\FaturaYonetim\\fatura.db yolundadır. Uygulama açılınca Entity Framework Core migration çalışır. Access kullanılmadı.")
    add_table(doc, ["Tablo", "Görevi", "İlişki"], [
        ["Kullanicilar", "Giriş, rol ve parola özeti", "Diğer tablolardan bağımsız"],
        ["Musteriler", "Müşteri kartı", "Bir müşterinin çok siparişi olur"],
        ["Urunler", "Ürün, fiyat, KDV ve stok", "Bir ürün çok sipariş satırında geçer"],
        ["Siparisler", "Sipariş başlığı, tarih ve durum", "Müşteriye bağlıdır, bir faturası olabilir"],
        ["SiparisKalemleri", "Siparişteki ürün, miktar ve tutar", "Sipariş ile ürünü bağlar"],
        ["Faturalar", "Fatura numarası, KDV ve ödeme durumu", "Bir siparişe bire bir bağlıdır"],
    ])
    add_picture(doc, "foy-er.png", 15.5)
    add_caption(doc, "Şekil 1. WinForms ekranlarının kullandığı tablolar ve ilişkiler.")
    add_text(doc, "Silme kuralları bilinçli seçildi. Siparişi olan müşteri, sipariş satırında geçen ürün ve faturası olan sipariş silinemez. Böylece fatura geçmişi kopmaz. Sipariş silinirse kalemleri birlikte silinir.")

    add_h(doc, "4. Sınıf yapısı ve mimari")
    add_text(doc, "Çözüm dört projeye ayrıldı. Arayüz iş kuralını kendi içinde tutmaz; servis arayüzünü çağırır. Servis, veritabanına Entity Framework Core ile gider.")
    add_table(doc, ["Proje", "Sorumluluk"], [
        ["FaturaYonetim.Core", "Musteri, Urun, Siparis, Fatura, Kullanici sınıfları ve enumlar"],
        ["FaturaYonetim.Data", "AppDbContext, SQLite bağlantısı, migration"],
        ["FaturaYonetim.Services", "İş kuralları, doğrulama, ML.NET tahmini"],
        ["FaturaYonetim.WinForms", "Giriş, menü ve DevExpress ekranları"],
    ])
    add_h(doc, "4.1. Kullanılan nesne tabanlı kavramlar", 2)
    add_bullets(doc, [
        "Sınıflar ve nesneler: her kart bir sınıftır. Sipariş, kalem listesini kendi üzerinde taşır.",
        "Kapsülleme: alanlar property olarak durur. StokKritik gibi hesaplanan özellik ürün sınıfındadır. Parola düz metin saklanmaz; PasswordHasher özet üretir.",
        "Kalıtım ve çok biçimlilik: OdemeKurali soyut sınıftır. BekleyenKural, KismiKural ve OdenmisKural aynı KalanTutar ve Aciklama sözleşmesini farklı uygular. Fatura ekranı kuralı ödeme durumuna göre seçer.",
        "Soyut sınıf ve arayüz: OdemeKurali soyuttur. IMusteriService, IUrunService, ISiparisService, IFaturaService ve ISatisTahminService arayüzleri servislerin sözleşmesidir.",
        "Koleksiyon ve generic yapı: sipariş kalemleri List içinde tutulur. Servisler IReadOnlyList ve IDbContextFactory kullanır.",
        "İstisna yönetimi: kayıt, silme ve giriş işlemleri try/catch içindedir. Kural bozulunca kullanıcıya Türkçe uyarı çıkar.",
        "Katmanlar: form, servis ve veri erişimi ayrı projelerdedir.",
    ])
    add_text(doc, "Sipariş kaydı bir işlem içinde yapılır. Stok yetmezse sipariş yazılmaz. Fatura numarası yıl ve sıra ile üretilir: FTR-2026-0001. Aynı sipariş ikinci kez faturalanamaz.")

    add_h(doc, "5. Ekran görüntüleri ile uygulamanın tanıtımı")
    add_text(doc, "Aşağıdaki görüntüler örnek kayıtlarla alındı. İlk giriş admin / admin hesabıyadır. Parola kullanıcı ekranından değiştirilebilir.")
    shots = [
        ("foy-giris.png", "Şekil 2. Giriş ekranı. DevExpress TextEdit ve SimpleButton kullanılır.", 11),
        ("foy-anasayfa.png", "Şekil 3. Ana sayfa günlük sipariş, ciro, bekleyen tahsilat ve kritik stoku gösterir.", 15.5),
        ("foy-musteriler.png", "Şekil 4. Müşteri listesi GridControl üzerindedir. Sağdaki form ile ekleme, güncelleme ve silme yapılır.", 15.5),
        ("foy-urunler.png", "Şekil 5. Ürün ve stok ekranı. Kritik stok satırı ayrı renkle işaretlenir.", 15.5),
        ("foy-siparisler.png", "Şekil 6. Sipariş ekranı. Müşteri ve ürün LookUpEdit ile seçilir, satır eklenir, stok düşülür.", 15.5),
        ("foy-faturalar.png", "Şekil 7. Fatura ekranı. Ödeme kuralının açıklaması ve kalan tutar seçili faturada görünür. PDF dışa aktarılır.", 15.5),
        ("foy-raporlar.png", "Şekil 8. Tarih aralığına göre satış raporu ve en çok satan ürünler.", 15.5),
        ("foy-yapayzeka.png", "Şekil 9. ML.NET tahmini. Yeterli geçmişte SSA, kısa geçmişte günlük ortalama kullanılır.", 15.5),
        ("foy-kullanicilar.png", "Şekil 10. Kullanıcı ekranı. Yönetici hesap açar; kişi kendi şifresini mevcut şifreyle değiştirir.", 15.5),
        ("foy-yedek.png", "Şekil 11. SQLite dosyasının yedeği alınır. Geri yükleme yalnız yöneticidedir.", 15.5),
    ]
    for name, caption, width in shots:
        add_picture(doc, name, width)
        add_caption(doc, caption)
    add_text(doc, "Doğrulama örnekleri denendi. Boş ürün kaydı “Ürün adı, fiyat, stok, kritik seviye ve KDV sayı olarak girilmelidir.” uyarısını verdi. Yanlış giriş “Kullanıcı adı veya şifre hatalı.” dedi. Siparişte müşteri veya satır yoksa kayıt başlamaz.")

    add_h(doc, "6. Karşılaşılan zorluklar ve çözümler")
    add_bullets(doc, [
        "İlk arayüz WPF idi. Föy Windows Forms ve DevExpress istediği için aynı servis katmanının üstüne yeni bir WinForms projesi eklendi. İş kuralları yeniden yazılmadı.",
        "DevExpress LookUpEdit, müşteri sınıfının bütün alanlarını ve sipariş listesini açılır pencerede gösteriyordu. Görünen kolon tek alana indirildi ve boş seçim için “Müşteri seçin” metni kondu.",
        "Kısmi ödemede ödenen tutar ayrı tutulmadığı için kalan tutar hesaplanamıyordu. Kısmi kural bunu açıkça söyler; ödenmiş faturada kalan sıfırdır.",
        "Satış geçmişi kısa olduğunda SSA modeli kurulamaz. Servis bu durumda günlük ortalamaya döner ve kullanılan yöntemi ekranda yazar.",
        "DevExpress deneme derlemesi lisans dosyası olmadan uyarı verir. Teslimden önce deneme veya lisans anahtarının bu makinede tanımlı olması gerekir.",
        "Kendi hesabının şifresini değiştirmek mevcut şifreyi ister. Kullanıcı ekranına bu alan eklendi.",
    ])

    add_h(doc, "7. Sonuç, GitHub bağlantısı ve kaynaklar")
    add_text(doc, "Program föydeki zorunlu başlıkları karşılar: C# Windows Forms, DevExpress grid ve form kontrolleri, SQLite, Entity Framework Core, CRUD, ilişkili tablolar, doğrulama, GitHub için README ve ML.NET ile satış tahmini. OOP tarafında sınıf, kapsülleme, soyut sınıf, kalıtım, çok biçimlilik, arayüz, koleksiyon, istisna yönetimi ve katman ayrımı kullanıldı.")
    add_text(doc, "Kaynak kod: https://github.com/ZehraNurKutan/FaturaYonetim")
    add_text(doc, "Çalıştırma: dotnet run --project src\\FaturaYonetim.WinForms")
    add_text(doc, "Yapay zeka kullanımı: uygulamadaki tahmin ML.NET ile yazıldı. Geliştirme sırasında kod, ekran düzeni ve bu rapor için yapay zeka aracından yardım alındı. Tasarım kararları, denenen senaryolar ve teslim edilen metin bu proje için düzenlendi.")
    add_h(doc, "Kaynaklar", 2)
    sources = [
        "Microsoft, Windows Forms, https://learn.microsoft.com/dotnet/desktop/winforms/",
        "Microsoft, Entity Framework Core, https://learn.microsoft.com/ef/core/",
        "Microsoft, ML.NET, https://learn.microsoft.com/dotnet/machine-learning/",
        "DevExpress WinForms, https://docs.devexpress.com/WindowsForms/",
        "QuestPDF, https://www.questpdf.com/",
        "SQLite, https://www.sqlite.org/",
        "FaturaYonetim deposu, https://github.com/ZehraNurKutan/FaturaYonetim",
    ]
    for i, src in enumerate(sources, 1):
        add_text(doc, f"[{i}] {src}", size=11, align="left", after=3)

    out = os.path.join(ROOT, "Donem-Projesi-Raporu.docx")
    doc.save(out)
    print(out)


if __name__ == "__main__":
    build()
