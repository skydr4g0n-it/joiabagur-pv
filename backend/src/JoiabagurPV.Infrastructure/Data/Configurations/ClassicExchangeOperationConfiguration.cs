using JoiabagurPV.Domain.Entities;
using JoiabagurPV.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

public class ClassicExchangeOperationConfiguration : IEntityTypeConfiguration<ClassicExchangeOperation>
{
    public void Configure(EntityTypeBuilder<ClassicExchangeOperation> builder)
    {
        builder.ToTable("ClassicExchangeOperations");

        builder.Property(e => e.PointOfSaleId)
            .IsRequired();

        builder.Property(e => e.PaymentMethodId)
            .IsRequired();

        builder.Property(e => e.NewSaleIdsCsv)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(e => e.ReturnIdsCsv)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(e => e.CashDue)
            .HasPrecision(18, 2);

        builder.Property(e => e.DifferenceAmount)
            .HasPrecision(18, 2);

        builder.Property(e => e.DifferenceCompensation)
            .HasConversion<int>()
            .HasDefaultValue(ClassicExchangeDifferenceCompensation.None);

        builder.HasOne(e => e.DifferenceRefundPaymentMethod)
            .WithMany()
            .HasForeignKey(e => e.DifferenceRefundPaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.DifferenceGiftCard)
            .WithMany()
            .HasForeignKey(e => e.DifferenceGiftCardId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.PointOfSaleId);

        builder.HasIndex(e => e.PaymentMethodId);

        builder.HasOne(e => e.PointOfSale)
            .WithMany()
            .HasForeignKey(e => e.PointOfSaleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.PaymentMethod)
            .WithMany()
            .HasForeignKey(e => e.PaymentMethodId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}