using DocuCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocuCore.Infrastructure.Persistence.Configurations;

public sealed class RecordConfiguration : IEntityTypeConfiguration<Record>
{
    public void Configure(EntityTypeBuilder<Record> builder)
    {
        builder.ToTable("Records", t =>
        {
            t.HasCheckConstraint("CK_Records_SequenceNumber_Positive", "[SequenceNumber] > 0");
        });

        builder.HasKey(e => e.Id);

        builder.Property(e => e.Code)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(e => e.SequenceNumber)
            .IsRequired();

        builder.Property(e => e.Title)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(e => e.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(e => e.CreatedAtUtc)
            .IsRequired();

        builder.Property(e => e.RowVersion)
            .IsRowVersion();

        builder.HasIndex(e => e.Code)
            .IsUnique()
            .HasDatabaseName("UX_Records_Code");

        builder.HasIndex(e => e.RecordTypeVersionId)
            .HasDatabaseName("IX_Records_RecordTypeVersionId");

        builder.HasIndex(e => e.Status)
            .HasDatabaseName("IX_Records_Status");

        builder.HasIndex(e => e.CreatedAtUtc)
            .HasDatabaseName("IX_Records_CreatedAtUtc");

        builder.HasIndex(e => e.Title)
            .HasDatabaseName("IX_Records_Title");

        builder.HasMany(e => e.FieldValues)
            .WithOne()
            .HasForeignKey(e => e.RecordId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Documents)
            .WithOne()
            .HasForeignKey(e => e.RecordId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
