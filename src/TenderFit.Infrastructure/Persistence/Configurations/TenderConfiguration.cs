using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenderFit.Domain.Entities;

namespace TenderFit.Infrastructure.Persistence.Configurations;

internal sealed class TenderConfiguration : IEntityTypeConfiguration<Tender>
{
    public void Configure(EntityTypeBuilder<Tender> builder)
    {
        builder.ToTable("tenders");

        // The source id is the key, so imports upsert by it.
        builder.HasKey(tender => tender.Id);
        builder.Property(tender => tender.Id).ValueGeneratedNever();

        builder.Property(tender => tender.DisplayNo).IsRequired().HasMaxLength(32);
        builder.HasIndex(tender => tender.DisplayNo).IsUnique();

        builder.Property(tender => tender.Title).IsRequired();
        builder.Property(tender => tender.CustomerName).IsRequired();
        builder.Property(tender => tender.CustomerTin).IsRequired().HasMaxLength(32);
        builder.Property(tender => tender.EstimatedCost).HasPrecision(20, 2);
        builder.Property(tender => tender.Currency).HasColumnType("char(3)");
        builder.Property(tender => tender.RegionKey).HasMaxLength(32);
        builder.Property(tender => tender.Categories).IsRequired();

        builder.HasOne<SnapshotRun>()
            .WithMany()
            .HasForeignKey(tender => tender.SnapshotRunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(tender => tender.SourceUrl);

        builder.HasIndex(tender => tender.EndAt);
        builder.HasIndex(tender => tender.CustomerTin);
        builder.HasIndex(tender => tender.Categories).HasMethod("gin");
    }
}
