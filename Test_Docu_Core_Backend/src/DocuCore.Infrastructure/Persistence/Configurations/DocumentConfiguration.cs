using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocuCore.Infrastructure.Persistence.Configurations;

public sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("Documents");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.FileName)
            .HasMaxLength(255)
            .IsRequired();

        builder.Property(e => e.ContentType)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(e => e.FileSizeBytes)
            .IsRequired();

        builder.Property(e => e.StorageKey)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(e => e.Sha256Hash)
            .HasMaxLength(64)
            .IsFixedLength();

        builder.Property(e => e.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.StorageStatus)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired()
            .HasDefaultValue(StorageStatus.Uploading);

        builder.Property(e => e.Description)
            .HasMaxLength(500);

        builder.Property(e => e.CreatedAtUtc)
            .IsRequired();

        builder.HasIndex(e => e.RecordId)
            .HasDatabaseName("IX_Documents_RecordId");

        builder.HasIndex(e => e.Sha256Hash)
            .HasFilter("[Sha256Hash] IS NOT NULL")
            .HasDatabaseName("IX_Documents_Sha256Hash");

        builder.HasIndex(e => new { e.RecordId, e.StorageStatus })
            .HasDatabaseName("IX_Documents_RecordId_StorageStatus");
    }
}
