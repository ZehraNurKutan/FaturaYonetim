# -*- coding: utf-8 -*-
"""YMH219 Fatura Yönetimi proje raporunu üretir."""
import os
from PIL import Image, ImageDraw, ImageFont
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import matplotlib.dates as mdates
from datetime import datetime
from docx import Document
from docx.shared import Pt, Cm, RGBColor, Mm, Emu
from docx.enum.text import WD_ALIGN_PARAGRAPH, WD_LINE_SPACING
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import OxmlElement
from docx.oxml.ns import qn

ROOT = os.path.dirname(os.path.abspath(__file__))
GORSEL = os.path.join(ROOT, "gorseller")
os.makedirs(GORSEL, exist_ok=True)

BRAND = (26, 90, 104)
INK = (28, 25, 22)
MUTED = (90, 86, 80)
LINE = (196, 192, 184)
SOFT = (232, 244, 246)
PAPER = (255, 255, 255)
AMBER = (184, 122, 46)


def font(size, bold=False):
    name = "segoeuib.ttf" if bold else "segoeui.ttf"
    return ImageFont.truetype(os.path.join(r"C:\Windows\Fonts", name), size)


def new_canvas(w, h):
    img = Image.new("RGB", (w, h), PAPER)
    return img, ImageDraw.Draw(img)


def rounded(draw, box, radius, fill, outline=None, width=2):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def center_text(draw, xy, text, fnt, fill):
    box = draw.textbbox((0, 0), text, font=fnt)
    tw, th = box[2] - box[0], box[3] - box[1]
    draw.text((xy[0] - tw / 2, xy[1] - th / 2), text, font=fnt, fill=fill)


def crop_frame(path):
    img = Image.open(path).convert("RGB")
    px = img.load()
    w, h = img.size
    left = 0
    while left < 24:
        dark = 0
        steps = 0
        for y in range(0, h, 8):
            steps += 1
            r, g, b = px[left, y][:3]
            if r < 25 and g < 25 and b < 25:
                dark += 1
        if steps == 0 or dark / steps < 0.75:
            break
        left += 1
    if left:
        img = img.crop((left, 0, w, h))
    return img


def save(img, name):
    path = os.path.join(GORSEL, name)
    img.save(path, "PNG")
    return path


def draw_gantt():
    tasks = [
        ("Analiz ve kapsam", "2026-10-01", "2026-10-10"),
        ("Katmanlar ve veritabanı", "2026-10-08", "2026-10-24"),
        ("Müşteri ve ürün ekranları", "2026-10-20", "2026-11-07"),
        ("Sipariş ve stok kuralları", "2026-11-03", "2026-11-18"),
        ("Fatura ve PDF çıktısı", "2026-11-16", "2026-11-28"),
        ("Panel ve satış raporu", "2026-11-25", "2026-12-06"),
        ("Kullanıcı, yetki, yedek", "2026-12-04", "2026-12-12"),
        ("Test ve dokümantasyon", "2026-12-10", "2026-12-18"),
    ]
    fig, ax = plt.subplots(figsize=(11.2, 4.8), dpi=140)
    fig.patch.set_facecolor("white")
    ax.set_facecolor("white")
    for i, (name, a, b) in enumerate(tasks):
        start = datetime.fromisoformat(a)
        end = datetime.fromisoformat(b)
        ax.barh(i, (end - start).days, left=start, height=0.55, color="#1A5A68", zorder=3)
        ax.text(start, i, "  " + name, va="center", ha="left", color="white", fontsize=8, fontname="Segoe UI")
    ax.set_yticks([])
    ax.set_ylim(len(tasks) - 0.6, -0.7)
    ax.xaxis.set_major_formatter(mdates.DateFormatter("%d %b"))
    ax.set_xlim(datetime(2026, 9, 28), datetime(2026, 12, 20))
    ax.grid(axis="x", color="#E6E2DA", zorder=0)
    ax.tick_params(colors="#534F49")
    for spine in ax.spines.values():
        spine.set_color("#D4D0C8")
    ax.set_title("Fatura Yönetimi iş planı  ·  Ekim – Aralık 2026", loc="left", fontsize=12, color="#1A5A68", pad=12, fontname="Segoe UI")
    fig.tight_layout()
    path = os.path.join(GORSEL, "gantt.png")
    fig.savefig(path)
    plt.close()
    return path


def box(draw, x, y, w, h, title, lines):
    rounded(draw, (x, y, x + w, y + h), 10, PAPER, BRAND, 2)
    draw.rectangle((x, y, x + w, y + 32), fill=BRAND)
    center_text(draw, (x + w / 2, y + 16), title, font(15, True), (255, 255, 255))
    yy = y + 44
    for line in lines:
        draw.text((x + 12, yy), line, font=font(13), fill=INK)
        yy += 20


def draw_class():
    img, d = new_canvas(1680, 980)
    d.text((40, 24), "Alan modeli  ·  sınıf diyagramı", font=font(26, True), fill=BRAND)
    d.text((40, 62), "Oklar ilişkiyi ve çokluğu gösterir. Servisler bu sınıfları doğrudan ekrana açmaz; arayüzlerin arkasındadır.", font=font(15), fill=MUTED)
    box(d, 40, 120, 280, 250, "Musteri", ["+ Id", "+ Ad, SoyadUnvan", "+ TelNo, Email", "+ Adres", "+ VergiNo", "+ VergiDairesi", "+ OlusturmaTarihi", "+ TamAd()"])
    box(d, 460, 120, 300, 230, "Siparis", ["+ Id", "+ MusteriId", "+ SiparisTarihi", "+ TeslimTarihi", "+ Durum", "+ ToplamTutar"])
    box(d, 900, 120, 300, 230, "SiparisKalemi", ["+ Id", "+ SiparisId, UrunId", "+ Miktar", "+ BirimFiyat", "+ AraToplam"])
    box(d, 1320, 120, 310, 250, "Urun", ["+ Id", "+ UrunAdi, Birim", "+ BirimFiyat", "+ KDVOrani", "+ StokMiktari", "+ KritikStokSeviyesi", "+ StokKritik"])
    box(d, 40, 520, 300, 250, "Fatura", ["+ Id", "+ SiparisId", "+ FaturaNo", "+ FaturaTarihi", "+ ToplamTutar", "+ KDVTutari", "+ GenelToplam", "+ OdemeDurumu"])
    box(d, 400, 560, 300, 230, "Kullanici", ["+ Id", "+ KullaniciAdi", "+ SifreHash", "+ AdSoyad", "+ Rol", "+ Aktif"])
    box(d, 760, 560, 320, 230, "TedarikSiparis", ["+ Id, UrunId", "+ Miktar", "+ OlusturmaTarihi", "+ TeslimTarihi", "+ Durum", "+ Not"])
    box(d, 1140, 560, 490, 250, "OtomasyonKaydi / EpostaIsaret", ["OtomasyonKaydi: Tarih, Tur, Mesaj", "EpostaIsaret: MessageId, Tarih,", "Basarili, Ozet", "", "Bu iki sınıf günlük ve yinelenen", "posta kaydı içindir."])
    f = font(14, True)
    d.line((320, 230, 460, 230), fill=BRAND, width=3)
    d.text((340, 200), "1        *", font=f, fill=BRAND)
    d.line((760, 230, 900, 230), fill=BRAND, width=3)
    d.text((790, 200), "1        *", font=f, fill=BRAND)
    d.line((1200, 250, 1320, 250), fill=BRAND, width=3)
    d.text((1210, 220), "*        1", font=f, fill=BRAND)
    d.line((180, 370, 180, 520), fill=BRAND, width=3)
    d.text((190, 430), "1", font=f, fill=BRAND)
    d.text((190, 480), "0..1", font=f, fill=BRAND)
    d.line((1475, 370, 1475, 470), fill=BRAND, width=2)
    d.line((1475, 470, 920, 470), fill=BRAND, width=2)
    d.line((920, 470, 920, 560), fill=BRAND, width=2)
    d.text((1100, 442), "1 ürün  * tedarik", font=f, fill=BRAND)
    return save(img, "sinif.png")


def oval(draw, cx, cy, rx, ry, text):
    draw.ellipse((cx - rx, cy - ry, cx + rx, cy + ry), fill=SOFT, outline=BRAND, width=2)
    center_text(draw, (cx, cy), text, font(15), INK)


def stick(draw, x, y, name):
    d = draw
    d.ellipse((x - 16, y, x + 16, y + 32), outline=BRAND, width=3)
    d.line((x, y + 32, x, y + 78), fill=BRAND, width=3)
    d.line((x - 26, y + 50, x + 26, y + 50), fill=BRAND, width=3)
    d.line((x, y + 78, x - 22, y + 118), fill=BRAND, width=3)
    d.line((x, y + 78, x + 22, y + 118), fill=BRAND, width=3)
    center_text(d, (x, y + 145), name, font(16, True), BRAND)


def draw_usecase():
    img, d = new_canvas(1500, 920)
    d.text((40, 24), "Kullanım senaryosu diyagramı", font=font(26, True), fill=BRAND)
    rounded(d, (230, 90, 1180, 860), 16, PAPER, BRAND, 3)
    d.text((250, 104), "Fatura Yönetimi", font=font(16, True), fill=BRAND)
    cases = [
        (420, 190, "Oturum aç / kapat"),
        (700, 190, "Tema değiştir"),
        (980, 190, "Müşteri kaydı"),
        (420, 320, "Ürün ve stok"),
        (700, 320, "Sipariş oluştur"),
        (980, 320, "Sipariş durumu"),
        (420, 450, "Fatura kes"),
        (700, 450, "Ödeme durumu"),
        (980, 450, "PDF indir"),
        (420, 580, "Satış raporu"),
        (700, 580, "Yedek al"),
        (980, 580, "Yedekten yükle"),
        (700, 730, "Kullanıcı yönetimi"),
    ]
    for x, y, t in cases:
        oval(d, x, y, 120, 38, t)
    stick(d, 110, 280, "Personel")
    stick(d, 1360, 280, "Yönetici")
    for x, y, _ in cases:
        if x < 800:
            d.line((140, 360, x - 120, y), fill=LINE, width=2)
        else:
            d.line((1330, 360, x + 120, y), fill=LINE, width=2)
    d.line((1330, 400, 820, 730), fill=BRAND, width=2)
    d.text((250, 800), "Kesikli yetki: yedekten yükleme ve kullanıcı yönetimi yalnız yönetici rolündedir.", font=font(15), fill=MUTED)
    return save(img, "usecase.png")


def draw_activity():
    img, d = new_canvas(1100, 1280)
    d.text((40, 20), "Siparişten faturaya etkinlik diyagramı", font=font(24, True), fill=BRAND)
    steps = [
        (160, "Başla", "term"),
        (280, "Oturum aç", "act"),
        (400, "Giriş doğru mu?", "dec"),
        (540, "Müşteri ve ürün satırı seç", "act"),
        (660, "Stok yeterli mi?", "dec"),
        (800, "Siparişi kaydet, stok düş", "act"),
        (920, "Fatura numarası ve KDV hesapla", "act"),
        (1040, "PDF üret, ödeme durumunu işle", "act"),
        (1160, "Bitir", "term"),
    ]
    cx = 420
    for y, text, kind in steps:
        if kind == "term":
            rounded(d, (cx - 70, y, cx + 70, y + 44), 22, BRAND, BRAND, 2)
            center_text(d, (cx, y + 22), text, font(16, True), (255, 255, 255))
        elif kind == "dec":
            d.polygon([(cx, y - 8), (cx + 150, y + 28), (cx, y + 64), (cx - 150, y + 28)], fill=SOFT, outline=BRAND)
            center_text(d, (cx, y + 28), text, font(15, True), INK)
        else:
            rounded(d, (cx - 210, y, cx + 210, y + 52), 8, PAPER, BRAND, 2)
            center_text(d, (cx, y + 26), text, font(16), INK)
    for i in range(len(steps) - 1):
        y1 = steps[i][0] + (44 if steps[i][2] != "dec" else 64)
        y2 = steps[i + 1][0] - (8 if steps[i + 1][2] == "dec" else 0)
        d.line((cx, y1, cx, y2), fill=BRAND, width=2)
        d.polygon([(cx, y2), (cx - 6, y2 - 10), (cx + 6, y2 - 10)], fill=BRAND)
    d.text((760, 430), "Hayır: hata mesajı", font=font(14), fill=AMBER)
    d.text((760, 690), "Hayır: yetersiz stok", font=font(14), fill=AMBER)
    d.line((570, 428, 740, 428), fill=AMBER, width=2)
    d.line((570, 688, 740, 688), fill=AMBER, width=2)
    return save(img, "aktivite.png")


def draw_sequence():
    img, d = new_canvas(1600, 780)
    d.text((40, 20), "Fatura kesme  ·  sıra diyagramı", font=font(26, True), fill=BRAND)
    actors = [
        (120, "Kullanıcı"),
        (420, "Faturalar\nViewModel"),
        (740, "FaturaService"),
        (1060, "AppDbContext"),
        (1380, "FaturaPdf\nService"),
    ]
    for x, name in actors:
        rounded(d, (x - 80, 80, x + 80, 150), 8, SOFT, BRAND, 2)
        lines = name.split("\n")
        yy = 100 if len(lines) == 1 else 92
        for line in lines:
            center_text(d, (x, yy), line, font(14, True), BRAND)
            yy += 22
        d.line((x, 150, x, 720), fill=LINE, width=2)
    msgs = [
        (1, 0, 1, "Siparişi seç, fatura oluştur"),
        (2, 1, 2, "CreateFromSiparis(siparisId)"),
        (3, 2, 3, "Sipariş, kalem ve müşteriyi getir"),
        (4, 3, 2, "Kayıtlar"),
        (5, 2, 3, "FTR-yıl-sıra no ile faturayı yaz"),
        (6, 1, 4, "Export(fatura, dosyaYolu)"),
        (7, 4, 0, "PDF dosyası hazır"),
    ]
    for i, (n, a, b, text) in enumerate(msgs):
        y = 200 + i * 70
        x1, x2 = actors[a][0], actors[b][0]
        d.line((x1, y, x2, y), fill=BRAND, width=2)
        tip = 10 if x2 > x1 else -10
        d.polygon([(x2, y), (x2 - tip, y - 5), (x2 - tip, y + 5)], fill=BRAND)
        label_x = (x1 + x2) / 2
        center_text(d, (label_x, y - 16), f"{n}. {text}", font(14), INK)
    return save(img, "sira.png")


def draw_interaction():
    img, d = new_canvas(1400, 820)
    d.text((40, 20), "İletişim diyagramı  ·  yedek alma", font=font(26, True), fill=BRAND)
    nodes = {
        "k": (220, 420, "Kullanıcı"),
        "v": (520, 220, "Yedekler\nViewModel"),
        "s": (900, 220, "YedekService"),
        "db": (1180, 460, "SQLite\nfatura.db"),
        "r": (520, 620, "AppRestarter"),
    }
    for key, (x, y, name) in nodes.items():
        rounded(d, (x - 90, y - 36, x + 90, y + 36), 10, SOFT, BRAND, 2)
        yy = y - 10 if "\n" in name else y
        for i, line in enumerate(name.split("\n")):
            center_text(d, (x, yy + i * 20), line, font(15, True), BRAND)
    links = [
        ("k", "v", "1. Yedek al"),
        ("v", "s", "2. YedekAl(yol)"),
        ("s", "db", "3. Dosyayı kopyala"),
        ("k", "v", "4. Yedekten yükle"),
        ("v", "s", "5. GeriYukle(yol)"),
        ("v", "r", "6. Uygulamayı kapat"),
    ]
    # draw a few clear arrows rather than overlapping all
    arrows = [
        ((300, 390), (450, 250), "1  Yedek al"),
        ((610, 210), (810, 210), "2  YedekAl"),
        ((990, 250), (1100, 420), "3  Kopyala"),
        ((300, 470), (450, 590), "4  Geri yükle"),
        ((600, 590), (1120, 500), "5  Üzerine yaz"),
        ((520, 580), (520, 500), "6  Yeniden başlat"),
    ]
    for (x1, y1), (x2, y2), label in arrows:
        d.line((x1, y1, x2, y2), fill=BRAND, width=2)
        d.text(((x1 + x2) / 2 + 6, (y1 + y2) / 2 - 18), label, font=font(14, True), fill=INK)
    d.text((40, 760), "Geri yükleme yalnız yönetici oturumunda çalışır. İşlem bitince uygulama kapanıp yeni veritabanıyla açılır.", font=font(15), fill=MUTED)
    return save(img, "iletisim.png")


def table_card(draw, x, y, w, title, rows):
    h = 36 + 22 * len(rows) + 12
    rounded(draw, (x, y, x + w, y + h), 8, PAPER, LINE, 2)
    draw.rectangle((x, y, x + w, y + 32), fill=BRAND)
    draw.text((x + 10, y + 6), title, font=font(14, True), fill=(255, 255, 255))
    yy = y + 40
    for row in rows:
        draw.text((x + 10, yy), row, font=font(12), fill=INK)
        yy += 20
    return h


def draw_er():
    img, d = new_canvas(1680, 980)
    d.text((40, 20), "Varlık-ilişki diyagramı", font=font(26, True), fill=BRAND)
    table_card(d, 40, 80, 300, "Musteriler", ["PK  Id", "Ad, SoyadUnvan", "TelNo, Email, Adres", "VergiNo, VergiDairesi", "OlusturmaTarihi"])
    table_card(d, 460, 80, 300, "Siparisler", ["PK  Id", "FK  MusteriId", "SiparisTarihi", "TeslimTarihi, Durum", "ToplamTutar"])
    table_card(d, 880, 80, 320, "SiparisKalemleri", ["PK  Id", "FK  SiparisId", "FK  UrunId", "Miktar, BirimFiyat", "AraToplam"])
    table_card(d, 1320, 80, 310, "Urunler", ["PK  Id", "UrunAdi, Birim", "BirimFiyat, KDVOrani", "StokMiktari", "KritikStokSeviyesi"])
    table_card(d, 460, 360, 300, "Faturalar", ["PK  Id", "FK  SiparisId  (tekil)", "UK  FaturaNo", "Toplam, KDV, GenelToplam", "OdemeDurumu"])
    table_card(d, 40, 400, 300, "Kullanicilar", ["PK  Id", "UK  KullaniciAdi", "SifreHash, AdSoyad", "Rol, Aktif"])
    table_card(d, 880, 420, 320, "TedarikSiparisler", ["PK  Id", "FK  UrunId", "Miktar, Durum, Not", "Olusturma / Teslim"])
    table_card(d, 1280, 460, 350, "Günlük tabloları", ["OtomasyonKayitlari", "EpostaIsaretleri", "MessageId tekil", "Ayarlar: otomasyon.json"])
    f = font(16, True)
    d.line((340, 160, 460, 160), fill=BRAND, width=3)
    d.text((360, 128), "1      N", font=f, fill=BRAND)
    d.line((760, 160, 880, 160), fill=BRAND, width=3)
    d.text((780, 128), "1      N", font=f, fill=BRAND)
    d.line((1200, 180, 1320, 180), fill=BRAND, width=3)
    d.text((1210, 148), "N      1", font=f, fill=BRAND)
    d.line((610, 250, 610, 360), fill=BRAND, width=3)
    d.text((620, 290), "1 — 0..1", font=f, fill=BRAND)
    d.line((1470, 250, 1470, 330), fill=BRAND, width=2)
    d.line((1470, 330, 1040, 330), fill=BRAND, width=2)
    d.line((1040, 330, 1040, 420), fill=BRAND, width=2)
    d.text((1100, 300), "1 ürün, N tedarik", font=f, fill=BRAND)
    d.text((40, 920), "Silme kısıtları: siparişi olan müşteri, kalemde kullanılmış ürün ve faturalı sipariş silinmez / iptal edilmez.", font=font(16), fill=MUTED)
    return save(img, "er.png")


def draw_layers():
    img, d = new_canvas(1400, 420)
    d.text((30, 16), "Katmanlı mimari", font=font(24, True), fill=BRAND)
    layers = [
        (40, "App", "WPF ekranları, ViewModel,\nDI, tema, PDF dışa aktarma"),
        (380, "Services", "İş kuralları, arayüzler,\nşifre, yedek, rapor"),
        (720, "Data", "AppDbContext, Fluent API,\nmigration"),
        (1060, "Core", "Varlıklar ve enum’lar\n(UI ve EF bilmez)"),
    ]
    for x, title, body in layers:
        rounded(d, (x, 80, x + 300, 320), 14, PAPER, BRAND, 3)
        d.rectangle((x, 80, x + 300, 130), fill=BRAND)
        center_text(d, (x + 150, 105), title, font(22, True), (255, 255, 255))
        yy = 160
        for line in body.split("\n"):
            center_text(d, (x + 150, yy), line, font(16), INK)
            yy += 32
    for x in (340, 680, 1020):
        d.line((x, 200, x + 40, 200), fill=BRAND, width=3)
        d.polygon([(x + 40, 200), (x + 28, 194), (x + 28, 206)], fill=BRAND)
    return save(img, "katman.png")


def draw_invoice():
    img, d = new_canvas(900, 1120)
    d.rectangle((0, 0, 900, 1120), fill=(248, 246, 242))
    page = (40, 30, 860, 1090)
    rounded(d, page, 4, PAPER, None)
    d.text((80, 70), "FATURA", font=font(36, True), fill=BRAND)
    d.text((80, 116), "FaturaYönetim", font=font(16), fill=MUTED)
    d.text((560, 74), "FTR-2026-0001", font=font(22, True), fill=BRAND)
    d.text((560, 108), "Tarih: 18.12.2026", font=font(15), fill=MUTED)
    d.text((560, 132), "Sipariş: #1", font=font(15), fill=MUTED)
    d.line((80, 170, 820, 170), fill=LINE, width=2)
    d.text((80, 196), "Müşteri", font=font(16, True), fill=BRAND)
    d.text((80, 224), "Anadolu Teknik Ltd. Şti.", font=font(18, True), fill=INK)
    d.text((80, 252), "Sanayi Mah. 12. Cad. No:4, Elazığ", font=font(15), fill=INK)
    d.text((80, 276), "Harput   VN: 1111111111", font=font(15), fill=MUTED)
    headers = [(80, "Ürün"), (430, "Miktar"), (520, "Birim"), (630, "KDV"), (730, "Tutar")]
    d.rectangle((80, 330, 820, 368), fill=BRAND)
    for x, t in headers:
        d.text((x, 338), t, font=font(14, True), fill=(255, 255, 255))
    rows = [("A4 Fotokopi Kâğıdı", "2", "145,00", "%20", "290,00"), ("HDMI Kablo 2 m", "1", "220,00", "%20", "220,00")]
    y = 384
    for row in rows:
        vals = [80, 450, 520, 640, 730]
        for x, val in zip(vals, row):
            d.text((x, y), val, font=font(15), fill=INK)
        d.line((80, y + 28, 820, y + 28), fill=LINE, width=1)
        y += 40
    y = 520
    sums = [("Ara toplam", "510,00 ₺"), ("KDV", "102,00 ₺")]
    for label, val in sums:
        d.text((520, y), label, font=font(15), fill=INK)
        d.text((700, y), val, font=font(15), fill=INK)
        y += 28
    d.line((520, y, 820, y), fill=BRAND, width=2)
    y += 10
    d.text((520, y), "Genel toplam", font=font(16, True), fill=BRAND)
    d.text((690, y), "612,00 ₺", font=font(16, True), fill=BRAND)
    d.text((80, 680), "Ödeme durumu: Bekliyor", font=font(15), fill=MUTED)
    d.text((700, 1040), "Sayfa 1 / 1", font=font(13), fill=MUTED)
    return save(img, "fatura-pdf.png")


def set_run_font(run, name="Times New Roman", size=12, bold=False, italic=False, color=None):
    run.font.name = name
    run._element.rPr.rFonts.set(qn("w:eastAsia"), name)
    run.font.size = Pt(size)
    run.bold = bold
    run.italic = italic
    if color:
        run.font.color.rgb = RGBColor(*color)


def shade_cell(cell, hex_color):
    tc = cell._tc
    tcPr = tc.get_or_add_tcPr()
    shd = OxmlElement("w:shd")
    shd.set(qn("w:fill"), hex_color)
    shd.set(qn("w:val"), "clear")
    tcPr.append(shd)


def set_cell_border(cell):
    tc = cell._tc
    tcPr = tc.get_or_add_tcPr()
    tcBorders = OxmlElement("w:tcBorders")
    for edge in ("top", "left", "bottom", "right"):
        el = OxmlElement(f"w:{edge}")
        el.set(qn("w:val"), "single")
        el.set(qn("w:sz"), "4")
        el.set(qn("w:color"), "D4D0C8")
        tcBorders.append(el)
    tcPr.append(tcBorders)


def p_fmt(p, align="justify", before=0, after=8, line=1.5, first=None):
    p.alignment = {
        "justify": WD_ALIGN_PARAGRAPH.JUSTIFY,
        "center": WD_ALIGN_PARAGRAPH.CENTER,
        "left": WD_ALIGN_PARAGRAPH.LEFT,
        "right": WD_ALIGN_PARAGRAPH.RIGHT,
    }[align]
    pf = p.paragraph_format
    pf.space_before = Pt(before)
    pf.space_after = Pt(after)
    pf.line_spacing = line
    if first is not None:
        pf.first_line_indent = Cm(first)


def add_text(doc, text, size=12, bold=False, italic=False, align="justify", before=0, after=8, color=None, center_line=False):
    p = doc.add_paragraph()
    p_fmt(p, align, before, after)
    run = p.add_run(text)
    set_run_font(run, size=size, bold=bold, italic=italic, color=color)
    return p


def add_h(doc, text, level=1):
    p = doc.add_paragraph()
    p.style = doc.styles[f"Heading {level}"]
    p.clear()
    run = p.add_run(text)
    size = 16 if level == 1 else 13
    set_run_font(run, size=size, bold=True, color=BRAND)
    p_fmt(p, "left", 16 if level == 1 else 12, 6, 1.15)
    return p


def add_bullets(doc, items):
    for item in items:
        p = doc.add_paragraph(style="List Bullet")
        p.clear()
        run = p.add_run(item)
        set_run_font(run, size=12)
        p_fmt(p, "left", 0, 2, 1.15)


def add_table(doc, headers, rows, widths=None):
    table = doc.add_table(rows=1 + len(rows), cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = True
    for i, h in enumerate(headers):
        cell = table.rows[0].cells[i]
        cell.text = ""
        para = cell.paragraphs[0]
        run = para.add_run(h)
        set_run_font(run, size=11, bold=True, color=(255, 255, 255))
        shade_cell(cell, "1A5A68")
        set_cell_border(cell)
    for r, row in enumerate(rows):
        for c, val in enumerate(row):
            cell = table.rows[r + 1].cells[c]
            cell.text = ""
            para = cell.paragraphs[0]
            run = para.add_run(val)
            set_run_font(run, size=11)
            if r % 2 == 1:
                shade_cell(cell, "F6F4F0")
            set_cell_border(cell)
    if widths:
        for row in table.rows:
            for i, w in enumerate(widths):
                row.cells[i].width = Cm(w)
    doc.add_paragraph()
    return table


def add_caption(doc, text):
    add_text(doc, text, size=11, italic=True, align="center", before=2, after=12, color=(80, 76, 70))


def add_picture(doc, path, width=16.0):
    if not os.path.exists(path):
        add_text(doc, f"[Görsel bulunamadı: {os.path.basename(path)}]", italic=True, align="center")
        return
    if "gorseller" in path.replace("/", "\\") and os.path.basename(path)[:2].isdigit() or os.path.basename(path).startswith("0"):
        img = crop_frame(path)
        tmp = path + ".crop.png"
        img.save(tmp)
        path = tmp
    p = doc.add_paragraph()
    p_fmt(p, "center", 8, 2, 1.0)
    run = p.add_run()
    run.add_picture(path, width=Cm(width))


def footer_page(section):
    section.different_first_page_header_footer = True
    section.first_page_footer.is_linked_to_previous = False
    section.first_page_footer.paragraphs[0].text = ""
    footer = section.footer
    footer.is_linked_to_previous = False
    p = footer.paragraphs[0]
    p.alignment = WD_ALIGN_PARAGRAPH.CENTER
    run1 = p.add_run("YMH219  ·  Fatura / Sipariş Yönetimi  ·  ")
    set_run_font(run1, size=9, color=(90, 86, 80))
    fld1 = OxmlElement("w:fldChar")
    fld1.set(qn("w:fldCharType"), "begin")
    instr = OxmlElement("w:instrText")
    instr.set(qn("xml:space"), "preserve")
    instr.text = " PAGE "
    fld2 = OxmlElement("w:fldChar")
    fld2.set(qn("w:fldCharType"), "end")
    run2 = p.add_run()
    set_run_font(run2, size=9)
    run2._r.append(fld1)
    run2._r.append(instr)
    run2._r.append(fld2)


def build():
    diagrams = {
        "gantt": draw_gantt(),
        "sinif": draw_class(),
        "usecase": draw_usecase(),
        "aktivite": draw_activity(),
        "sira": draw_sequence(),
        "iletisim": draw_interaction(),
        "er": draw_er(),
        "katman": draw_layers(),
        "pdf": draw_invoice(),
    }

    doc = Document()
    for section in doc.sections:
        section.page_width = Mm(210)
        section.page_height = Mm(297)
        section.left_margin = Cm(2.5)
        section.right_margin = Cm(2.5)
        section.top_margin = Cm(2.3)
        section.bottom_margin = Cm(2.2)
    normal = doc.styles["Normal"]
    normal.font.name = "Times New Roman"
    normal.font.size = Pt(12)
    normal._element.rPr.rFonts.set(qn("w:eastAsia"), "Times New Roman")

    # Kapak
    for _ in range(2):
        add_text(doc, "", size=12, after=0)
    for line, size, bold in [
        ("T.C.", 14, True),
        ("FIRAT ÜNİVERSİTESİ", 18, True),
        ("TEKNOLOJİ FAKÜLTESİ", 16, True),
        ("Yazılım Mühendisliği Bölümü", 14, False),
    ]:
        add_text(doc, line, size=size, bold=bold, align="center", before=2, after=2, color=BRAND if bold else INK)
    add_text(doc, "", after=6)
    add_text(doc, "YMH219 – NESNE TABANLI PROGRAMLAMA", size=14, bold=True, align="center", before=10, after=2)
    add_text(doc, "Dersi Proje Uygulaması ve Dokümantasyonu", size=13, align="center", after=10)
    add_text(doc, "FATURA / SİPARİŞ YÖNETİMİ", size=20, bold=True, align="center", before=12, after=12, color=BRAND)
    add_text(doc, "Geliştiren", size=12, align="center", before=16, after=2)
    add_text(doc, "235541117  Zehra Nur KUTAN", size=14, bold=True, align="center", after=12)
    add_text(doc, "Proje Yürütücüleri", size=12, align="center", before=8, after=2)
    add_text(doc, "Dr. Öğr. Üyesi V. Cem BAYDOĞAN", size=12, align="center", after=0)
    add_text(doc, "Arş. Gör. Beyzanur DURMUŞ", size=12, align="center", after=16)
    add_text(doc, "ARALIK – 2026", size=13, bold=True, align="center", before=18)
    doc.add_page_break()

    add_h(doc, "ÖNSÖZ VE TEŞEKKÜR", 1)
    add_text(doc, "Hayatım boyunca ve bu çalışma süresince desteklerini esirgemeyen aileme ve arkadaşlarıma teşekkür ederim. Projenin konusu, kapsamı ve teslim biçimi konusunda yol gösteren Dr. Öğr. Üyesi V. Cem Baydoğan’a ve Arş. Gör. Beyzanur Durmuş’a teşekkür ederim.")
    add_text(doc, "Bu projeyi gerçekleştirirken yararlandığım her kaynağı kaynaklar bölümünde bildirdiğimi taahhüt ederim.")
    add_text(doc, "Zehra Nur KUTAN", bold=True, align="right", before=12)

    add_h(doc, "İÇİNDEKİLER", 1)
    toc = [
        "1. Giriş",
        "1.1. Projenin tanıtılması",
        "1.2. Projenin amacı",
        "1.3. Projenin kapsamı",
        "1.4. Kullanılacak teknolojiler",
        "2. Proje planı",
        "2.1. Sistemin kullanıcıları",
        "2.2. GANT iş akış diyagramı",
        "2.3. İşlevsel ihtiyaçlar",
        "2.4. İşlevsel olmayan ihtiyaçlar",
        "2.5. UML diyagramları",
        "3. Proje gerçekleştirilmesi",
        "3.1. Modüllerin ve formların tasarımı",
        "3.2. Veritabanı tasarımı",
        "3.3. Çıktılar ve raporlar",
        "4. Projede öngörülen eksiklikler",
        "4.1. Planda olup tamamlanmayan işler",
        "4.2. Projeyi zenginleştirecek modüller",
        "5. Proje teslim",
        "6. Sonuç",
        "7. Kaynaklar",
    ]
    for line in toc:
        add_text(doc, line, size=12, align="left", before=0, after=1)
    doc.add_page_break()

    add_h(doc, "1. GİRİŞ", 1)
    add_h(doc, "1.1. Projenin Tanıtılması", 2)
    add_text(doc, "Fatura / Sipariş Yönetimi, küçük bir işletmenin müşteri, ürün, sipariş ve fatura işini tek masaüstü programda toplamak için geliştirilmiş bir uygulamadır. Ayrı bir veritabanı sunucusu kurulmaz. Kayıtlar kullanıcının bilgisayarındaki bir SQLite dosyasında durur. Program açılınca bekleyen şema güncellemesi kendisi uygulanır.")
    add_text(doc, "Ekran, iş kuralı ve veri birbirinden ayrılmıştır. Bu ayrım nesne tabanlı programlama dersinin konusuyla örtüşür: her varlığın kendi sınıfı, her işin kendi servisi ve her ekranın kendi görünüm modeli vardır. Arayüz WPF ile yazılmıştır ve MVVM düzenindedir. Görünüm, düğmeye basıldığında doğrudan veritabanına gitmez; komut, görünüm modeline, oradan servise iner.")
    add_picture(doc, diagrams["katman"], 16)
    add_caption(doc, "Şekil 1.1. Çözümün dört projesi. Ok, bağımlılık yönünü gösterir.")

    add_h(doc, "1.2. Projenin Amacı", 2)
    add_text(doc, "Amaç, sipariş alındığında stokun düşmesi, fatura kesildiğinde KDV’nin hesaplanması ve bu belgenin PDF olarak saklanabilmesidir. İşlemi yapan kişi giriş yapmak zorundadır. Yönetici, personel hesabı açabilir ve veritabanı yedeğini geri yükleyebilir. Gün içindeki sipariş, bekleyen tahsilat ve kritik stok ana sayfada görünür. Seçilen tarih aralığının cirosu rapor ekranında grafik olarak durur.")

    add_h(doc, "1.3. Projenin Kapsamı", 2)
    add_text(doc, "Kapsam içindeki işler şunlardır: müşteri kartı, ürün ve stok kartı, sipariş satırları, siparişten fatura, ödeme durumu, fatura PDF’i, gösterge paneli, dönemsel satış raporu, kullanıcı ve rol, açık ve koyu tema, yedek alma ve geri yükleme.")
    add_text(doc, "Kapsam dışında bırakılanlar şunlardır: Gelir İdaresi Başkanlığı e-Fatura bağlantısı, çok şubeli depo, barkod okuyucu, internet üzerinden sipariş ve muhasebe fişi. Kritik stoktan tedarik siparişi, e-postadan fatura okuma ve gece yedeği servis olarak yazılmıştır. Bu üç işin ekranı ve açılışta kendiliğinden çalışması 4. bölümde eksik iş olarak belirtilmiştir.")

    add_h(doc, "1.4. Kullanılacak Teknolojiler", 2)
    add_text(doc, "Uygulama .NET 8 üzerinde çalışır. Hedef çerçeve net8.0-windows olduğu için Windows masaüstü içindir.")
    add_table(doc, ["Parça", "Sürüm", "Görevi"], [
        ["C# / .NET", "8", "Dil ve çalışma zamanı"],
        ["WPF", ".NET 8", "Pencere ve formlar"],
        ["CommunityToolkit.Mvvm", "8.4.0", "Komut ve özellik bildirimi"],
        ["MaterialDesignThemes", "5.2.1", "Simge ve temel denetim"],
        ["Entity Framework Core", "8.0.11", "Nesne-ilişki eşlemesi"],
        ["SQLite", "EF sağlayıcısı", "Tek dosyalık veritabanı"],
        ["QuestPDF", "2024.12.3", "Fatura PDF’i"],
        ["LiveCharts2", "2.0.0-rc5.4", "Satış grafiği"],
        ["MailKit", "4.8.0", "IMAP ile e-posta okuma"],
        ["PBKDF2-SHA256", "100.000 tur", "Parola özeti"],
    ])
    add_caption(doc, "Tablo 1.1. Kullanılan başlıca teknolojiler.")
    add_text(doc, "Parola düz metin saklanmaz. Özet, rastgele tuz ve PBKDF2 ile üretilir. Karşılaştırma sabit süreli yapılır. IMAP parolası, Windows’un kullanıcıya bağlı veri korumasıyla dosyaya yazılacak biçimde hazırlanmıştır. Yedek dosyası kullanıcının seçtiği konuma kopyalanır.")

    add_h(doc, "2. PROJE PLANI", 1)
    add_h(doc, "2.1. Sistemin Kullanıcıları", 2)
    add_text(doc, "Sistemde iki rol vardır. İlk kurulumda kullanıcı adı ve parolası admin olan bir yönetici hesabı yoksa program bu hesabı kendisi açar. Personel hesabını yönetici ekler.")
    add_table(doc, ["Kullanıcı", "Ne yapar", "Yapamadığı"], [
        ["Personel", "Müşteri, ürün, sipariş, fatura, rapor ve yedek alma. Kendi parolasını değiştirir.", "Başka kullanıcı açamaz. Yedeği geri yükleyemez."],
        ["Yönetici", "Personelin yaptığı her iş, kullanıcı hesabı ve yedekten geri yükleme.", "Kendi hesabını silemez veya pasif yapamaz."],
    ])
    add_caption(doc, "Tablo 2.1. Roller.")
    add_text(doc, "Personel oturumunda sol menüde “Kullanıcılar” yerine “Hesabım” yazar. Yönetici oturumunda aynı yer kullanıcı listesini açar.")

    add_h(doc, "2.2. GANT İş Akış Diyagramı", 2)
    add_text(doc, "İş Ekim 2026’da analizle başlamış, Aralık 2026’da dokümantasyonla kapanmıştır. Çubuklar birbirinin üzerine biner; bir ekran bitmeden sonrakinin veri modeli düşünülmüştür.")
    add_picture(doc, diagrams["gantt"], 16)
    add_caption(doc, "Şekil 2.1. Proje takvimi.")

    add_h(doc, "2.3. İşlevsel İhtiyaçlar (Olmazsa Olmazlar)", 2)
    add_bullets(doc, [
        "Kullanıcı adı ve parola ile giriş. Hatalı girişte mesaj gösterilir, ekran açılmaz.",
        "Müşteri ekleme, arama, güncelleme. Siparişi olan müşteri silinemez.",
        "Ürün ekleme. Birim, fiyat, KDV oranı, stok ve kritik seviye tutulur. Stok kritik seviyenin altına inince satır işaretlenir.",
        "Sipariş en az bir satırdan oluşur. Kayıtta stok yetersizse işlem yapılmaz ve stok düşülmez. İptal edilince stok geri yazılır. Faturası kesilmiş sipariş iptal edilemez.",
        "Fatura yalnız faturalanmamış bir siparişten kesilir. Numara FTR-yıl-sıra biçimindedir ve tekrar etmez. Ara toplam, KDV ve genel toplam sipariş satırlarından hesaplanır.",
        "Ödeme durumu bekliyor, kısmi veya ödendi olabilir.",
        "Seçilen fatura A4 PDF olarak dışa aktarılır.",
        "Ana sayfa bugünkü siparişi, bekleyen tahsilatı, açık siparişi ve kritik stoku gösterir.",
        "Rapor ekranı tarih aralığına göre ciro, en çok satan ürün ve müşteri cirosunu verir.",
        "Yedek dosyası alınır. Geri yükleme yöneticiye açıktır ve ardından program kapanır.",
    ])

    add_h(doc, "2.4. İşlevsel Olmayan İhtiyaçlar (İlave Özellikler)", 2)
    add_bullets(doc, [
        "Açık ve koyu tema, sol menüden değiştirilir.",
        "Arama kutuları listeyi süzerek daraltır.",
        "SQLite dosyası %LocalAppData%\\FaturaYonetim\\fatura.db yolundadır. Sunucu kurulumu yoktur.",
        "Şema, program açılırken Migrate ile güncellenir.",
        "Kritik stok için tedarik siparişi, IMAP kutusundan fatura metni okuma ve gece yedeği servis katmanında hazırlanmıştır. Çalışma şekli 4.1’de açıklanmıştır.",
        "İleride SQL Server’a geçmek, EF sağlayıcısını değiştirmekle sınırlı kalacak biçimde düşünülmüştür.",
    ])

    add_h(doc, "2.5. UML Diyagramları", 2)
    add_text(doc, "Aşağıdaki diyagramlar teslim edilen koddaki sınıflara göredir. Sınıf diyagramı alan modelini, kullanım senaryosu kim ne yapar sorusunu, etkinlik siparişten faturaya giden yolu, sıra diyagramı fatura kesilirken katmanlar arasındaki çağrıyı, iletişim diyagramı yedek alma ve geri yüklemeyi gösterir.")
    add_picture(doc, diagrams["usecase"], 15.5)
    add_caption(doc, "Şekil 2.2. Kullanım senaryosu diyagramı.")
    add_picture(doc, diagrams["sinif"], 16)
    add_caption(doc, "Şekil 2.3. Sınıf diyagramı.")
    add_picture(doc, diagrams["aktivite"], 14)
    add_caption(doc, "Şekil 2.4. Etkinlik diyagramı.")
    add_picture(doc, diagrams["sira"], 16)
    add_caption(doc, "Şekil 2.5. Sıra diyagramı.")
    add_picture(doc, diagrams["iletisim"], 15.5)
    add_caption(doc, "Şekil 2.6. İletişim diyagramı.")

    add_h(doc, "3. PROJE GERÇEKLEŞTİRİLMESİ", 1)
    add_h(doc, "3.1. Modüllerin ve Tüm Formların Tasarımı", 2)
    add_text(doc, "Pencere solda sabit bir menü, sağda seçilen modülden oluşur. Menüde ana sayfa, müşteriler, ürünler, siparişler, faturalar, raporlar, kullanıcılar ve yedek vardır. Altta oturumdaki ad, rol, çıkış ve tema düğmesi durur. Liste ekranlarının ortak düzeni şudur: solda arama ve tablo, sağda kayıt formu. Zorunlu alanlar yıldızla işaretlidir.")

    screens = [
        ("01-giris.png", "Şekil 3.1. Giriş formu.",
         "Program açılınca önce giriş kartı gelir. Kullanıcı adı ve parola boş bırakılamaz. Kartın altındaki kutu, ilk hesap bilgilerini yazar: kullanıcı adı admin, parola admin. Bu hesap veritabanında hiç kullanıcı yoksa oluşturulur. Doğru girişten sonra menü açılır. Yanlış girişte kırmızı bir uyarı çıkar, içerideki ekranlar görünmez."),
        ("02-anasayfa.png", "Şekil 3.2. Ana sayfa.",
         "Dört kart bugünkü sipariş adedini ve cirosunu, bekleyen tahsilatı, açık siparişi ve kritik stok adedini gösterir. Açık sipariş, iptal ve tamamlananların dışındakilerdir. Altta son siparişler, son faturalar ve kritik stok listesi vardır. Kritik stokta miktar, birim ve eşik birlikte okunur. Demo veride bugün iki sipariş, bir açık fatura ve kritik seviyedeki toner görünür."),
        ("03-musteriler.png", "Şekil 3.3. Müşteri formu.",
         "Arama; ad, telefon, e-posta veya vergi numarasına bakar. Tabloda ünvan, telefon, e-posta, vergi numarası, vergi dairesi ve kayıt tarihi vardır. Sağ formda ad ve soyad veya ünvan zorunludur. Telefon, e-posta, vergi numarası, vergi dairesi ve adres isteğe bağlıdır. Vergi numarası 10 veya 11 hanedir. Satıra tıklanınca form dolar ve kayıt güncellenir. Yeni düğmesi formu temizler. Siparişi bulunan müşteride silme reddedilir."),
        ("04-urunler.png", "Şekil 3.4. Ürün ve stok formu.",
         "Ürün adı, birim, birim fiyat, KDV oranı, stok miktarı ve kritik stok seviyesi girilir. Birim listesinde adet, kilogram, litre, paket, kutu ve metre vardır. KDV oranı 0, 1, 10 veya 20 seçilebilir. Stok, kritik seviyenin altındaysa satır turuncu boyanır ve “Kritik” yazılır. Üstte yalnız kritik kayıtları gösteren bir süzgeç vardır. Sipariş satırında kullanılmış ürün silinemez."),
        ("05-siparisler.png", "Şekil 3.5. Sipariş formu.",
         "Arama müşteri adına veya sipariş numarasına bakar. Durum süzgeci beklemede, onaylandı, kargoda, tamamlandı ve iptal değerlerini taşır. Yeni siparişte müşteri seçilir, istenirse teslim tarihi verilir, üründen satır eklenir. Miktar ve o anki birim fiyat satıra yazılır. Toplam, satırların ara toplamıdır. Kayıt bir işlem (transaction) içindedir: stok yetmezse hiçbir satır düşülmez. Listede durum değiştirilebilir. İptal, stoku geri koyar. Faturası olan sipariş iptal edilemez ve silinemez."),
        ("06-faturalar.png", "Şekil 3.6. Fatura formu.",
         "Liste fatura numarası, tarih, müşteri, ödeme durumu ve genel toplama göre okunur. Ödeme süzgeci tümü, bekliyor, kısmi ve ödendi seçeneklerini sunar. Sağda henüz faturası olmayan siparişler durur. Seçilip “Fatura oluştur” denince numara üretilir, KDV satırdaki ürün oranından hesaplanır. Seçili faturanın ödeme durumu değiştirilebilir ve PDF dışa aktarılır. Aynı siparişe ikinci fatura kesilmez. Fatura numarası veritabanında tekildir."),
        ("07-raporlar.png", "Şekil 3.7. Rapor formu.",
         "Dönem kutusu bu ay gibi hazır aralıklar sunar. Başlangıç ve bitiş elle de değiştirilir. Kartlar sipariş cirosunu, fatura cirosunu, tahsil edileni ve bekleyen tahsilatı ayırır. Tahsil edilen, ödendi işaretli faturalardır. Bekleyen tahsilat, bekliyor ve kısmi kayıtların toplamıdır. Altta sipariş cirosunun günlere göre grafiği, en çok satan ürünler ve müşteri cirosu vardır. İptal edilmiş sipariş ciroya katılmaz."),
        ("08-kullanicilar.png", "Şekil 3.8. Kullanıcı formu.",
         "Yönetici; kullanıcı adı, ad soyad, rol ve parolayla hesap açar. Parola en az dört karakterdir ve iki kez aynı yazılır. Rol, yönetici veya kullanıcıdır. Hesap pasif yapılabilir. Oturumdaki kişi kendi kaydını silemez ve kendisini pasif yapamaz. Parola değişirken mevcut parola da istenir. Personel bu listeyi görmez; yalnız kendi adını ve parolasını düzenler."),
        ("09-yedek.png", "Şekil 3.9. Yedek formu.",
         "Ekran, veritabanı dosyasının yolunu, boyutunu ve son değişiklik zamanını yazar. Yedek al, müşteri, ürün, sipariş, fatura ve kullanıcı kayıtlarının kopyasını seçilen dosyaya kaydeder. Yedekten yükle, seçilen dosyayı mevcut verinin üzerine yazar. Bu düğme yalnız yöneticiye açıktır. Yükleme bitince program kapanır; böylece açık bağlantı eski dosyayı tutmaya devam etmez."),
    ]
    for fname, cap, body in screens:
        add_picture(doc, os.path.join(GORSEL, fname), 16)
        add_caption(doc, cap)
        add_text(doc, body)

    add_h(doc, "3.2. Veritabanı Tasarımı (ER Diyagramı)", 2)
    add_text(doc, "Tablolar Fluent API ile adlandırılmıştır. Para alanları 18,2 duyarlığındadır. Stok miktarı 18,3’tür. Müşteriden siparişe, siparişten satıra ve üründen satıra ilişkiler Restrict silme ile kuruludur. Satır, sipariş silinirse onunla birlikte silinir. Fatura ile sipariş bire bir bağlıdır; bir siparişin tek faturası olur.")
    add_picture(doc, diagrams["er"], 16)
    add_caption(doc, "Şekil 3.10. Varlık-ilişki diyagramı.")
    add_table(doc, ["Tablo", "Anahtar", "Önemli kural"], [
        ["Musteriler", "Id", "Ad ve ünvan zorunlu. Vergi no en çok 20 karakter."],
        ["Urunler", "Id", "Ürün adı zorunlu. Kritik seviye varsayılanı 5."],
        ["Siparisler", "Id, FK MusteriId", "Durum enum olarak saklanır. Tutar satırlardan gelir."],
        ["SiparisKalemleri", "Id, FK Siparis, FK Urun", "Ara toplam = miktar × birim fiyat."],
        ["Faturalar", "Id, tekil SiparisId, tekil FaturaNo", "Genel toplam = ara toplam + KDV."],
        ["Kullanicilar", "Id, tekil KullaniciAdi", "Parola özeti. Rol 0 personel, 1 yönetici."],
    ])
    add_caption(doc, "Tablo 3.1. Temel tablolar.")
    add_text(doc, "Sipariş durumu 0 beklemede, 1 onaylandı, 2 kargoda, 3 tamamlandı, 4 iptaldir. Ödeme durumu 0 bekliyor, 1 kısmi, 2 ödendi şeklindedir. Fatura numarası o yılın önekiyle aranır ve bir sonraki sıra dört haneye tamamlanır. Örnek: FTR-2026-0001.")

    add_h(doc, "3.3. Çıktılar ve Raporlar", 2)
    add_text(doc, "Her faturanın PDF’i QuestPDF ile A4 sayfaya basılır. Başlıkta FATURA yazısı, fatura numarası, tarih ve sipariş numarası vardır. Gövde müşteri ünvanını, adresi ve varsa vergi dairesi ile vergi numarasını yazar. Tabloda ürün, miktar, birim fiyat, KDV oranı ve satır tutarı bulunur. Sağ altta ara toplam, KDV ve genel toplam yer alır. Altta ödeme durumu düz metin olarak okunur. Sayfa numarası alt bilgidedir. Tutarlar Türkçe sayı biçimi ve lira simgesiyle yazılır.")
    add_picture(doc, diagrams["pdf"], 12.5)
    add_caption(doc, "Şekil 3.11. FTR-2026-0001 numaralı faturanın PDF düzeni. Ara toplam 510,00 TL, KDV 102,00 TL, genel toplam 612,00 TL.")
    add_text(doc, "Ekrandaki rapor PDF değildir. Dönem seçilince kartlar ve grafik yenilenir. Grafik, iptal dışı siparişlerin gün gün cirosudur. Aralık uzunsa seri aya göre gruplanır. En çok satan ürün miktar ve tutarla, müşteri cirosu sipariş adedi ve tutarla listelenir. Bu çıktı karar vermek içindir; resmi belge PDF faturadır.")

    add_h(doc, "4. PROJEDE ÖNGÖRÜLEN EKSİKLİKLER", 1)
    add_h(doc, "4.1. Proje planında yapılması planlanmış ancak eksik kalan modüller", 2)
    add_text(doc, "Üç otomasyon işi servis olarak yazıldı, teslim edilen pencerede bitmedi.")
    add_bullets(doc, [
        "Kritik stok düşünce tedarik siparişi açan sınıf vardır. Bu siparişlerin listelendiği, teslim alındığı veya iptal edildiği bir form yoktur.",
        "E-postadan fatura okuyan sınıf vardır. Gövde “Müşteri:”, “E-posta:” ve “Kalem: ürün x miktar” satırlarını bekler. IMAP sunucusu, kapısı ve aralığı bir ayar dosyasına yazılacak biçimdedir. Bu ayarların girildiği ekran yoktur. E-posta faturası varsayılan olarak kapalıdır.",
        "Gece yedeği servisi, ayardaki saatte kopya alacak biçimde yazılmıştır. Saati değiştiren bir ekran yoktur.",
        "Bu üç işi süreyle tarayan arka plan sınıfı kodun içindedir fakat uygulama açılırken çalışan hizmet listesine eklenmemiştir. Bu yüzden program açıkken kendiliğinden tetiklenmezler.",
        "Tedarik siparişi, e-posta işareti ve otomasyon günlüğü modele eklenmiştir. İlk migration bu tabloları içermez. Açılıştaki Migrate onları oluşturmaz.",
    ])
    add_text(doc, "Bunların dışında müşteri, ürün, sipariş, fatura, rapor, kullanıcı ve elle yedek ekranları çalışır durumdadır.")

    add_h(doc, "4.2. Projeye eklenmesi içeriği zenginleştirecek modüller", 2)
    add_bullets(doc, [
        "e-Fatura veya e-Arşiv gönderimi ve gelen belgenin kabulü.",
        "Müşteri cari ekstresi: fatura, tahsilat ve bakiye aynı listede.",
        "Raporun Excel’e alınması.",
        "Barkod veya ürün kodu ile stok satırı bulma.",
        "Vadesi geçen fatura için hatırlatma.",
        "Birden fazla depo ve depolar arası transfer.",
        "Ekran bazında daha ince yetki. Bugün ayrım yönetici ve personelden ibarettir.",
    ])

    add_h(doc, "5. PROJE TESLİM", 1)
    add_text(doc, "Teslim, kaynak kod ve çalışan programdır. Ayrı bir veritabanı kurulumu istenmez. Bilgisayarda .NET 8 masaüstü çalışma zamanı bulunmalıdır. Kaynak koddan çalıştırmak için .NET 8 SDK da gerekir. Depo adresi: https://github.com/ZehraNurKutan/Fatura-Yonetim")
    add_text(doc, "Kaynak koddan açmak için proje klasöründe şu komutlar yeterlidir:", align="left")
    add_text(doc, "dotnet restore", align="left", after=0)
    add_text(doc, "dotnet build", align="left", after=0)
    add_text(doc, "dotnet run --project src\\FaturaYonetim.App", align="left")
    add_text(doc, "Kurulum dosyası istenirse Release derlemesi bir klasöre yayınlanır. Aşağıdaki komut, .NET 8 yüklü bir Windows makinede çalışan bir exe üretir:", align="left")
    add_text(doc, "dotnet publish src\\FaturaYonetim.App -c Release -o yayin", align="left")
    add_text(doc, "yayin klasöründeki FaturaYonetim.exe çift tıklanır. İlk açılışta şema oluşturulur ve admin hesabı hazırlanır. Girişten sonra menü kullanılabilir. Veritabanı dosyası exe’nin yanında değil, kullanıcının yerel uygulama klasöründedir. Yedek bu dosyanın kopyasıdır.")
    add_picture(doc, os.path.join(GORSEL, "01-giris.png"), 15)
    add_caption(doc, "Şekil 5.1. İlk çalıştırmada gelen giriş ekranı. Hesap bilgisi kartın içindedir.")
    add_table(doc, ["Adım", "Ne yapılır"], [
        ["1", ".NET 8 Desktop Runtime kurulur. Kaynaktan derlenecekse SDK kurulur."],
        ["2", "Depo indirilir veya yayin klasöründeki exe açılır."],
        ["3", "Giriş: admin / admin. Parola hemen kullanıcı ekranından değiştirilebilir."],
        ["4", "Müşteri ve ürün kartı açılır, sipariş kaydedilir, faturası kesilir, PDF saklanır."],
        ["5", "Yedek alınır. Geri yükleme denenecekse önce yedek kopyası bir kenara konur."],
    ])
    add_caption(doc, "Tablo 5.1. Kurulum ve ilk kullanım.")

    add_h(doc, "6. SONUÇ", 1)
    add_text(doc, "Program, küçük bir işletmenin günlük satış kaydını tek pencerede toplar. Tercih edilmesinin nedeni kurulumun hafif olmasıdır: SQL Server açılmaz, dosya kopyalanınca veri de taşınır. Katmanlar sayesinde fatura hesabı ekranın içine gömülmemiştir. Stok düşme ve fatura yazma işlem içinde yapılır; yarıda kalan kayıt veriyi bozmaz. PDF, dersin istediği belge çıktısını karşılar. Rol ayrımı, personelin yedek geri yüklemesini ve kullanıcı silmesini engeller.")
    add_text(doc, "Eksiği, otomasyonun pencereye ve açılışa bağlanmamış olmasıdır. Servis duruyor, ekranı ve migration’ı durmuyor. e-Fatura olmadığı için belge işletmenin kendi kaydıdır, resmi elektronik fatura değildir. Arama ve listeler bugünkü veri büyüklüğü için yeterlidir; on binlerce satırda sayfalama eklemek gerekir.")
    add_text(doc, "Bu çalışma bana sınıf, arayüz ve katman ayrımını bir ödev iskeletinin dışında kullandırmıştır. Görünüm modelinin servisi çağırması, servisin EF bağlamını doğrudan formdan gizlemesi ve parolanın özetlenerek saklanması, derste gördüğüm nesne sorumluluğunu somutlaştırmıştır. Hata mesajlarının kullanıcı cümlesi olarak dönmesi de iş kuralını ekranda tekrar yazmamak için gerekmiştir.")

    add_h(doc, "7. KAYNAKLAR", 1)
    sources = [
        "Microsoft, “Windows Presentation Foundation”, https://learn.microsoft.com/dotnet/desktop/wpf/",
        "Microsoft, “Entity Framework Core”, https://learn.microsoft.com/ef/core/",
        "Microsoft, “SQLite EF Core Database Provider”, https://learn.microsoft.com/ef/core/providers/sqlite/",
        ".NET Community Toolkit, “CommunityToolkit.Mvvm”, https://github.com/CommunityToolkit/dotnet",
        "Material Design In XAML Toolkit, https://github.com/MaterialDesignInXAML/MaterialDesignInXamlToolkit",
        "QuestPDF, https://www.questpdf.com/",
        "LiveCharts2, https://github.com/beto-rodriguez/LiveCharts2",
        "MailKit, https://github.com/jstedfast/MailKit",
        "Kutan, Z. N., Fatura-Yonetim kaynak kodu, https://github.com/ZehraNurKutan/Fatura-Yonetim",
    ]
    for i, src in enumerate(sources, 1):
        add_text(doc, f"[{i}]  {src}", size=12, align="left", before=0, after=4)

    footer_page(doc.sections[0])
    settings = doc.settings.element
    update = OxmlElement("w:updateFields")
    update.set(qn("w:val"), "true")
    settings.append(update)

    out = os.path.join(ROOT, "YMH219-Fatura-Yonetim-Raporu.docx")
    doc.save(out)
    print(out)


if __name__ == "__main__":
    build()
