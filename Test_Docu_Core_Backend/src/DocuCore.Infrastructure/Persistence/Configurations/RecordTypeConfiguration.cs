using DocuCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocuCore.Infrastructure.Persistence.Configurations;

public sealed class RecordTypeConfiguration : IEntityTypeConfiguration<RecordType>
{
    public void Configure(EntityTypeBuilder<RecordType> builder)
    {
        builder.ToTable("RecordTypes");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Name)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(e => e.Prefix)
            .HasMaxLength(10)
            .IsRequired();

        builder.Property(e => e.Description)
            .HasMaxLength(1000);

        builder.Property(e => e.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.Property(e => e.CurrentVersionId);

        builder.Property(e => e.CreatedAtUtc)
            .IsRequired();

        builder.Property(e => e.RowVersion)
            .IsRowVersion();

        builder.HasIndex(e => e.Prefix)
            .IsUnique()
            .HasDatabaseName("UX_RecordTypes_Prefix");

        builder.HasIndex(e => e.Name)
            .HasDatabaseName("IX_RecordTypes_Name");

        builder.HasIndex(e => e.IsActive)
            .HasDatabaseName("IX_RecordTypes_IsActive");

        builder.HasMany(e => e.Versions)
            .WithOne()
            .HasForeignKey(e => e.RecordTypeId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Counter)
            .WithOne()
            .HasForeignKey<RecordCounter>(e => e.RecordTypeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
