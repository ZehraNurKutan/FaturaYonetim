using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class MusteriConfiguration : IEntityTypeConfiguration<Musteri>
{
    public void Configure(EntityTypeBuilder<Musteri> builder)
    {
        builder.ToTable("Musteriler");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Ad).IsRequired().HasMaxLength(100);
        builder.Property(x => x.SoyadUnvan).IsRequired().HasMaxLength(150);
        builder.Property(x => x.TelNo).HasMaxLength(30);
        builder.Property(x => x.Email).HasMaxLength(150);
        builder.Property(x => x.Adres).HasMaxLength(500);
        builder.Property(x => x.VergiNo).HasMaxLength(20);
        builder.Property(x => x.VergiDairesi).HasMaxLength(100);
        builder.Property(x => x.OlusturmaTarihi).IsRequired();

        builder.Ignore(x => x.TamAd);

        builder.HasIndex(x => x.VergiNo);
        builder.HasIndex(x => new { x.Ad, x.SoyadUnvan });
    }
}
