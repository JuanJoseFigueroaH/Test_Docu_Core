using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocuCore.Infrastructure.Persistence.Configurations;

public sealed class FieldDefinitionConfiguration : IEntityTypeConfiguration<FieldDefinition>
{
    public void Configure(EntityTypeBuilder<FieldDefinition> builder)
    {
        builder.ToTable("FieldDefinitions");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.FieldKey)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.Name)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.Label)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.DataType)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.IsRequired)
            .IsRequired();

        builder.Property(e => e.DisplayOrder)
            .IsRequired();

        builder.Property(e => e.DefaultValue)
            .HasMaxLength(500);

        builder.Property(e => e.ValidationPattern)
            .HasMaxLength(500);

        builder.Property(e => e.IsDeleted)
            .IsRequired()
            .HasDefaultValue(false);

        builder.Property(e => e.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(e => new { e.RecordTypeVersionId, e.FieldKey })
            .IsUnique()
            .HasDatabaseName("UX_FieldDefinitions_VersionId_FieldKey");

        builder.HasIndex(e => new { e.RecordTypeVersionId, e.Name })
            .IsUnique()
            .HasDatabaseName("UX_FieldDefinitions_VersionId_Name");

        builder.HasMany(e => e.Options)
            .WithOne()
            .HasForeignKey(e => e.FieldDefinitionId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
