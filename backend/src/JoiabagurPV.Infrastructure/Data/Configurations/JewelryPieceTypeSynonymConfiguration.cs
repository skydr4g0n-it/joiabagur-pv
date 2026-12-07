using JoiabagurPV.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

public class JewelryPieceTypeSynonymConfiguration : IEntityTypeConfiguration<JewelryPieceTypeSynonym>
{
    public const int SynonymTextMaxLength = 128;

    public void Configure(EntityTypeBuilder<JewelryPieceTypeSynonym> builder)
    {
        builder.ToTable("JewelryPieceTypeSynonyms");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.SynonymText)
            .IsRequired()
            .HasMaxLength(SynonymTextMaxLength);

        builder.HasIndex(e => e.SynonymText)
            .IsUnique();

        builder.HasOne(e => e.PieceType)
            .WithMany()
            .HasForeignKey(e => e.PieceTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}