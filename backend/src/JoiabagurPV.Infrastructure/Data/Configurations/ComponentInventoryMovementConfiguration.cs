using JoiabagurPV.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

/// <summary>
/// EF Core configuration for component inventory movements.
/// </summary>
public class ComponentInventoryMovementConfiguration : IEntityTypeConfiguration<ComponentInventoryMovement>
{
    public void Configure(EntityTypeBuilder<ComponentInventoryMovement> builder)
    {
        builder.ToTable("ComponentInventoryMovements");

        builder.HasKey(m => m.Id);

        builder.Property(m => m.ComponentInventoryId)
            .IsRequired();

        builder.Property(m => m.MovementType)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(m => m.QuantityChange)
            .IsRequired();

        builder.Property(m => m.QuantityBefore)
            .IsRequired();

        builder.Property(m => m.QuantityAfter)
            .IsRequired();

        builder.Property(m => m.Reason)
            .HasMaxLength(500);

        builder.Property(m => m.UserId)
            .IsRequired();

        builder.Property(m => m.MovementDate)
            .IsRequired();

        builder.HasIndex(m => m.ComponentInventoryId);
        builder.HasIndex(m => m.MovementDate);
        builder.HasIndex(m => new { m.ComponentInventoryId, m.MovementDate });
        builder.HasIndex(m => m.SaleId);
        builder.HasIndex(m => m.ReturnId);
        builder.HasIndex(m => m.TransferId);

        builder.HasOne(m => m.ComponentInventory)
            .WithMany(i => i.Movements)
            .HasForeignKey(m => m.ComponentInventoryId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Sale>()
            .WithMany()
            .HasForeignKey(m => m.SaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Return>()
            .WithMany()
            .HasForeignKey(m => m.ReturnId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
