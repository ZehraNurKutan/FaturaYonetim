using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class OtomasyonKaydiConfiguration : IEntityTypeConfiguration<OtomasyonKaydi>
{
    public void Configure(EntityTypeBuilder<OtomasyonKaydi> builder)
    {
        builder.ToTable("OtomasyonKayitlari");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Tarih).IsRequired();
        builder.Property(x => x.Tur).IsRequired().HasMaxLength(20);
        builder.Property(x => x.Mesaj).IsRequired().HasMaxLength(500);

        builder.HasIndex(x => x.Tarih);
    }
}
