using DocuCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocuCore.Infrastructure.Persistence.Configurations;

public sealed class RecordCounterConfiguration : IEntityTypeConfiguration<RecordCounter>
{
    public void Configure(EntityTypeBuilder<RecordCounter> builder)
    {
        builder.ToTable("RecordCounters");

        builder.HasKey(e => e.RecordTypeId);

        builder.Property(e => e.LastNumber)
            .IsRequired()
            .HasDefaultValue(0);

        builder.Property(e => e.RowVersion)
            .IsRowVersion();
    }
}
