using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using TenderFit.Domain.Deals;
using TenderFit.Domain.Entities;

namespace TenderFit.Infrastructure.Persistence.Configurations;

internal sealed class DealConfiguration : IEntityTypeConfiguration<Deal>
{
    private static readonly ValueConverter<DealOutcome, string> OutcomeConverter = new(
        outcome => outcome.ToString().ToUpperInvariant(),
        value => Enum.Parse<DealOutcome>(value, ignoreCase: true));

    public void Configure(EntityTypeBuilder<Deal> builder)
    {
        builder.ToTable("deals");

        // The source deal id is the key: the source repeats rows, the importer dedupes by it.
        builder.HasKey(deal => deal.Id);
        builder.Property(deal => deal.Id).ValueGeneratedNever();

        builder.Property(deal => deal.DisplayNo).HasMaxLength(32);
        builder.Property(deal => deal.Title).IsRequired();
        builder.Property(deal => deal.CustomerName).IsRequired();
        builder.Property(deal => deal.CustomerTin).IsRequired().HasMaxLength(32);
        builder.Property(deal => deal.ProviderTin).HasMaxLength(32);
        builder.Property(deal => deal.StartCost).HasPrecision(20, 2);
        builder.Property(deal => deal.DealCost).HasPrecision(20, 2);
        builder.Property(deal => deal.Currency).HasColumnType("char(3)");
        builder.Property(deal => deal.Categories).IsRequired();

        // Stored by name, as the spec spells it (CONCLUDED, REJECTED, UNKNOWN): ordinals would
        // silently change meaning if the enum were reordered.
        builder.Property(deal => deal.Outcome).IsRequired().HasConversion(OutcomeConverter).HasMaxLength(16);

        builder.HasOne<SnapshotRun>()
            .WithMany()
            .HasForeignKey(deal => deal.SnapshotRunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(deal => deal.SourceUrl);

        builder.HasIndex(deal => new { deal.CustomerTin, deal.DealAt });
        builder.HasIndex(deal => deal.Categories).HasMethod("gin");
        builder.HasIndex(deal => deal.DealAt);
    }
}
