using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class SiparisKalemiConfiguration : IEntityTypeConfiguration<SiparisKalemi>
{
    public void Configure(EntityTypeBuilder<SiparisKalemi> builder)
    {
        builder.ToTable("SiparisKalemleri");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Miktar).HasPrecision(18, 3);
        builder.Property(x => x.BirimFiyat).HasPrecision(18, 2);
        builder.Property(x => x.AraToplam).HasPrecision(18, 2);

        builder.HasOne(x => x.Siparis)
            .WithMany(x => x.Kalemler)
            .HasForeignKey(x => x.SiparisId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.Urun)
            .WithMany(x => x.SiparisKalemleri)
            .HasForeignKey(x => x.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.SiparisId);
        builder.HasIndex(x => x.UrunId);
    }
}
