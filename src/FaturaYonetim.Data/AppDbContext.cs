using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace FaturaYonetim.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Musteri> Musteriler => Set<Musteri>();
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<Siparis> Siparisler => Set<Siparis>();
    public DbSet<SiparisKalemi> SiparisKalemleri => Set<SiparisKalemi>();
    public DbSet<Fatura> Faturalar => Set<Fatura>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<TedarikSiparis> TedarikSiparisler => Set<TedarikSiparis>();
    public DbSet<EpostaIsaret> EpostaIsaretleri => Set<EpostaIsaret>();
    public DbSet<OtomasyonKaydi> OtomasyonKayitlari => Set<OtomasyonKaydi>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
