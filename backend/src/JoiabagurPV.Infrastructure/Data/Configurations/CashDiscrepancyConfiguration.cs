using JoiabagurPV.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

public class CashDiscrepancyConfiguration : IEntityTypeConfiguration<CashDiscrepancy>
{
    public void Configure(EntityTypeBuilder<CashDiscrepancy> builder)
    {
        builder.ToTable("CashDiscrepancies");

        builder.Property(d => d.ExpectedAmount)
            .HasPrecision(18, 2);

        builder.Property(d => d.CountedAmount)
            .HasPrecision(18, 2);

        builder.Property(d => d.Difference)
            .HasPrecision(18, 2);

        builder.Property(d => d.Comment)
            .IsRequired()
            .HasMaxLength(500);

        builder.HasIndex(d => d.CashMovementId)
            .IsUnique();
    }
}