using DocuCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace DocuCore.Infrastructure.Persistence;

public sealed class DocuCoreDbContext(DbContextOptions<DocuCoreDbContext> options) : DbContext(options)
{
    public DbSet<RecordType> RecordTypes => Set<RecordType>();
    public DbSet<RecordTypeVersion> RecordTypeVersions => Set<RecordTypeVersion>();
    public DbSet<FieldDefinition> FieldDefinitions => Set<FieldDefinition>();
    public DbSet<FieldOption> FieldOptions => Set<FieldOption>();
    public DbSet<RecordCounter> RecordCounters => Set<RecordCounter>();
    public DbSet<Record> Records => Set<Record>();
    public DbSet<RecordFieldValue> RecordFieldValues => Set<RecordFieldValue>();
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<IdempotencyRecord> IdempotencyRecords => Set<IdempotencyRecord>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DocuCoreDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
