using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class TedarikSiparisConfiguration : IEntityTypeConfiguration<TedarikSiparis>
{
    public void Configure(EntityTypeBuilder<TedarikSiparis> builder)
    {
        builder.ToTable("TedarikSiparisler");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Miktar).HasPrecision(18, 3);
        builder.Property(x => x.OlusturmaTarihi).IsRequired();
        builder.Property(x => x.Durum).IsRequired();
        builder.Property(x => x.Not).HasMaxLength(300);

        builder.HasOne(x => x.Urun)
            .WithMany()
            .HasForeignKey(x => x.UrunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.UrunId);
        builder.HasIndex(x => x.Durum);
    }
}
