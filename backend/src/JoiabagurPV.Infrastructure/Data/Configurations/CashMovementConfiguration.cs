using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

public class CashMovementConfiguration : IEntityTypeConfiguration<CashMovement>
{
    public void Configure(EntityTypeBuilder<CashMovement> builder)
    {
        builder.ToTable("CashMovements");

        builder.Property(m => m.Amount)
            .HasPrecision(18, 2);

        builder.Property(m => m.Reason)
            .HasMaxLength(500);

        builder.Property(m => m.MovementType)
            .IsRequired();

        builder.Property(m => m.MovementDate)
            .IsRequired();

        builder.HasIndex(m => new { m.PointOfSaleId, m.MovementDate });
        builder.HasIndex(m => m.SessionId);

        builder.HasOne(m => m.PointOfSale)
            .WithMany()
            .HasForeignKey(m => m.PointOfSaleId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(m => m.User)
            .WithMany()
            .HasForeignKey(m => m.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(m => m.Discrepancy)
            .WithOne(d => d.CashMovement)
            .HasForeignKey<CashDiscrepancy>(d => d.CashMovementId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}