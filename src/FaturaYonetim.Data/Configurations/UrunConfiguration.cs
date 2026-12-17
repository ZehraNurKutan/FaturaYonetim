using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class UrunConfiguration : IEntityTypeConfiguration<Urun>
{
    public void Configure(EntityTypeBuilder<Urun> builder)
    {
        builder.ToTable("Urunler");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.UrunAdi).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Birim).IsRequired().HasMaxLength(30);
        builder.Property(x => x.BirimFiyat).HasPrecision(18, 2);
        builder.Property(x => x.KDVOrani).HasPrecision(5, 2);
        builder.Property(x => x.StokMiktari).HasPrecision(18, 3);
        builder.Property(x => x.KritikStokSeviyesi).HasPrecision(18, 3);

        builder.Ignore(x => x.StokKritik);

        builder.HasIndex(x => x.UrunAdi);
    }
}
