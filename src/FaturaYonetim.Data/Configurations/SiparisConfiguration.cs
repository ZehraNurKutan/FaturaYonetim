using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class SiparisConfiguration : IEntityTypeConfiguration<Siparis>
{
    public void Configure(EntityTypeBuilder<Siparis> builder)
    {
        builder.ToTable("Siparisler");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.SiparisTarihi).IsRequired();
        builder.Property(x => x.Durum).IsRequired();
        builder.Property(x => x.ToplamTutar).HasPrecision(18, 2);

        builder.HasOne(x => x.Musteri)
            .WithMany(x => x.Siparisler)
            .HasForeignKey(x => x.MusteriId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.MusteriId);
        builder.HasIndex(x => x.SiparisTarihi);
        builder.HasIndex(x => x.Durum);
    }
}
