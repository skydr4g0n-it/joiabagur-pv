using JoiabagurPV.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

public class ProductCatalogClassificationConfiguration : IEntityTypeConfiguration<ProductCatalogClassification>
{
    public const int TermLabelMaxLength = 64;
    public const int SourceHashLength = 64;

    public void Configure(EntityTypeBuilder<ProductCatalogClassification> builder)
    {
        builder.ToTable("ProductCatalogClassifications");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.ProductId)
            .IsRequired();

        builder.Property(e => e.MaterialsJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(e => e.StonesJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(e => e.ChainComponentIdsJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(e => e.ThreadComponentIdsJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(e => e.ArosComponentIdsJson)
            .IsRequired()
            .HasColumnType("jsonb")
            .HasDefaultValue("[]");

        builder.Property(e => e.ProposedSnapshotJson)
            .IsRequired()
            .HasColumnType("jsonb");

        builder.Property(e => e.SourceHash)
            .IsRequired()
            .HasMaxLength(SourceHashLength);

        builder.Property(e => e.ReviewStatus)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(e => e.ReviewOrigin)
            .IsRequired()
            .HasConversion<int>();

        builder.HasIndex(e => e.ProductId)
            .IsUnique();

        builder.HasIndex(e => e.ReviewStatus);

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<JewelryPieceType>()
            .WithMany()
            .HasForeignKey(e => e.JewelryPieceTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<User>()
            .WithMany()
            .HasForeignKey(e => e.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}