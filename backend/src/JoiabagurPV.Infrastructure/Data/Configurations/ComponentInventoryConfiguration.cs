using JoiabagurPV.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

/// <summary>
/// EF Core configuration for component stock at a point of sale.
/// </summary>
public class ComponentInventoryConfiguration : IEntityTypeConfiguration<ComponentInventory>
{
    public void Configure(EntityTypeBuilder<ComponentInventory> builder)
    {
        builder.ToTable("ComponentInventories");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.ComponentId)
            .IsRequired();

        builder.Property(i => i.PointOfSaleId)
            .IsRequired();

        builder.Property(i => i.Quantity)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(i => i.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasIndex(i => new { i.ComponentId, i.PointOfSaleId })
            .IsUnique();

        builder.HasIndex(i => i.PointOfSaleId);

        builder.HasOne(i => i.Component)
            .WithMany()
            .HasForeignKey(i => i.ComponentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(i => i.PointOfSale)
            .WithMany()
            .HasForeignKey(i => i.PointOfSaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(i => i.Movements)
            .WithOne(m => m.ComponentInventory)
            .HasForeignKey(m => m.ComponentInventoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
