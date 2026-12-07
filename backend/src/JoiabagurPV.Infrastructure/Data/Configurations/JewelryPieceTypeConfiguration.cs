using JoiabagurPV.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

public class JewelryPieceTypeConfiguration : IEntityTypeConfiguration<JewelryPieceType>
{
    public const int CodeMaxLength = 32;
    public const int DisplayNameMaxLength = 64;

    public void Configure(EntityTypeBuilder<JewelryPieceType> builder)
    {
        builder.ToTable("JewelryPieceTypes");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Code)
            .IsRequired()
            .HasMaxLength(CodeMaxLength);

        builder.HasIndex(e => e.Code)
            .IsUnique();

        builder.Property(e => e.DisplayName)
            .IsRequired()
            .HasMaxLength(DisplayNameMaxLength);

        builder.Property(e => e.SortOrder)
            .IsRequired();
    }
}