using DocuCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocuCore.Infrastructure.Persistence.Configurations;

public sealed class RecordTypeVersionConfiguration : IEntityTypeConfiguration<RecordTypeVersion>
{
    public void Configure(EntityTypeBuilder<RecordTypeVersion> builder)
    {
        builder.ToTable("RecordTypeVersions");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.VersionNumber)
            .IsRequired();

        builder.Property(e => e.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(e => e.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(Domain.Enums.VersionStatus.Draft);

        builder.Property(e => e.PublishedAtUtc);

        builder.Property(e => e.ChangeDescription)
            .HasMaxLength(2000);

        builder.Property(e => e.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(e => new { e.RecordTypeId, e.VersionNumber })
            .IsUnique()
            .HasDatabaseName("UX_RecordTypeVersions_RecordTypeId_VersionNumber");

        builder.HasIndex(e => new { e.RecordTypeId, e.Status })
            .HasDatabaseName("IX_RecordTypeVersions_RecordTypeId_Status");

        builder.HasMany(e => e.FieldDefinitions)
            .WithOne()
            .HasForeignKey(e => e.RecordTypeVersionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
