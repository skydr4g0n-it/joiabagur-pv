using JoiabagurPV.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

public class CatalogVocabularyTermConfiguration : IEntityTypeConfiguration<CatalogVocabularyTerm>
{
    public const int CanonicalCodeMaxLength = 64;
    public const int DisplayLabelMaxLength = 64;

    public void Configure(EntityTypeBuilder<CatalogVocabularyTerm> builder)
    {
        builder.ToTable("CatalogVocabularyTerms");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Domain)
            .IsRequired()
            .HasConversion<int>();

        builder.Property(e => e.CanonicalCode)
            .IsRequired()
            .HasMaxLength(CanonicalCodeMaxLength);

        builder.Property(e => e.DisplayLabel)
            .IsRequired()
            .HasMaxLength(DisplayLabelMaxLength);

        builder.HasIndex(e => new { e.Domain, e.CanonicalCode })
            .IsUnique();

        builder.HasMany(e => e.Synonyms)
            .WithOne(s => s.Term)
            .HasForeignKey(s => s.TermId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}