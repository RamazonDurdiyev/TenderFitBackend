using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TenderFit.Domain.Entities;

namespace TenderFit.Infrastructure.Persistence.Configurations;

internal sealed class SnapshotRunConfiguration : IEntityTypeConfiguration<SnapshotRun>
{
    public void Configure(EntityTypeBuilder<SnapshotRun> builder)
    {
        builder.ToTable("snapshot_runs");
        builder.HasKey(run => run.Id);
        builder.Property(run => run.Id).UseIdentityAlwaysColumn();

        builder.Property(run => run.RunId).IsRequired().HasMaxLength(64);
        builder.HasIndex(run => run.RunId).IsUnique();

        builder.Property(run => run.Source).IsRequired();
        builder.Property(run => run.FetchedAt).IsRequired();
        builder.Property(run => run.ImportedAt).IsRequired().HasDefaultValueSql("now()");
    }
}
