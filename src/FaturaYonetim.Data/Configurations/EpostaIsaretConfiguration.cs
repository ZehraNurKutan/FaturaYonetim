using FaturaYonetim.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FaturaYonetim.Data.Configurations;

public class EpostaIsaretConfiguration : IEntityTypeConfiguration<EpostaIsaret>
{
    public void Configure(EntityTypeBuilder<EpostaIsaret> builder)
    {
        builder.ToTable("EpostaIsaretleri");
        builder.HasKey(x => x.Id);

        builder.Property(x => x.MessageId).IsRequired().HasMaxLength(400);
        builder.Property(x => x.Tarih).IsRequired();
        builder.Property(x => x.Ozet).HasMaxLength(200);

        builder.HasIndex(x => x.MessageId).IsUnique();
    }
}
