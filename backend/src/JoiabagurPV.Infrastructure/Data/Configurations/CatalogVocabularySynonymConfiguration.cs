using JoiabagurPV.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace JoiabagurPV.Infrastructure.Data.Configurations;

public class CatalogVocabularySynonymConfiguration : IEntityTypeConfiguration<CatalogVocabularySynonym>
{
    public const int SynonymTextMaxLength = 128;

    public void Configure(EntityTypeBuilder<CatalogVocabularySynonym> builder)
    {
        builder.ToTable("CatalogVocabularySynonyms");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.SynonymText)
            .IsRequired()
            .HasMaxLength(SynonymTextMaxLength);

        builder.HasIndex(e => e.SynonymText)
            .IsUnique();

        builder.HasOne(e => e.Term)
            .WithMany(t => t.Synonyms)
            .HasForeignKey(e => e.TermId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}