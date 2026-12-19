using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TenderFit.Infrastructure.Persistence;

/// <summary>
/// Lets design-time tools (migrations) build the context without starting a host.
/// Scaffolding never connects, so a placeholder connection string is enough.
/// </summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<TenderFitDbContext>
{
    public TenderFitDbContext CreateDbContext(string[] args)
    {
        var builder = new DbContextOptionsBuilder<TenderFitDbContext>();
        PersistenceOptions.Configure(builder, "Host=localhost;Database=tenderfit");
        return new TenderFitDbContext(builder.Options);
    }
}
