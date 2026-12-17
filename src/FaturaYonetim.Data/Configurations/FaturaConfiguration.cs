using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class FaturaConfiguration : IEntityTypeConfiguration<Fatura>
{
    public void Configure(EntityTypeBuilder<Fatura> builder)
    {
        builder.ToTable("Faturalar");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.FaturaNo).IsRequired().HasMaxLength(30);
        builder.Property(x => x.FaturaTarihi).IsRequired();
        builder.Property(x => x.ToplamTutar).HasPrecision(18, 2);
        builder.Property(x => x.KDVTutari).HasPrecision(18, 2);
        builder.Property(x => x.GenelToplam).HasPrecision(18, 2);
        builder.Property(x => x.OdemeDurumu).IsRequired();

        builder.HasOne(x => x.Siparis)
            .WithOne(x => x.Fatura)
            .HasForeignKey<Fatura>(x => x.SiparisId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.FaturaNo).IsUnique();
        builder.HasIndex(x => x.SiparisId).IsUnique();
        builder.HasIndex(x => x.FaturaTarihi);
    }
}
