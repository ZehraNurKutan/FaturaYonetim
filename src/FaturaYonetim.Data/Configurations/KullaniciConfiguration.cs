using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class KullaniciConfiguration : IEntityTypeConfiguration<Kullanici>
{
    public void Configure(EntityTypeBuilder<Kullanici> builder)
    {
        builder.ToTable("Kullanicilar");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.KullaniciAdi).IsRequired().HasMaxLength(50);
        builder.Property(x => x.SifreHash).IsRequired().HasMaxLength(200);
        builder.Property(x => x.AdSoyad).HasMaxLength(150);
        builder.Property(x => x.Rol).IsRequired();

        builder.HasIndex(x => x.KullaniciAdi).IsUnique();
    }
}
