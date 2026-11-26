using DocuCore.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DocuCore.Infrastructure.Persistence.Configurations;

public sealed class RecordFieldValueConfiguration : IEntityTypeConfiguration<RecordFieldValue>
{
    public void Configure(EntityTypeBuilder<RecordFieldValue> builder)
    {
        builder.ToTable("RecordFieldValues", t =>
        {
        });

        builder.HasKey(e => new { e.RecordId, e.FieldDefinitionId });

        builder.Property(e => e.TextValue)
            .HasMaxLength(4000);

        builder.Property(e => e.NumberValue)
            .HasColumnType("decimal(18,6)");

        builder.Property(e => e.DateValue)
            .HasColumnType("date");

        builder.Property(e => e.OptionId);

        builder.HasIndex(e => new { e.FieldDefinitionId, e.TextValue })
            .HasFilter("[TextValue] IS NOT NULL")
            .HasDatabaseName("IX_RecordFieldValues_FieldDef_TextValue");

        builder.HasIndex(e => new { e.FieldDefinitionId, e.NumberValue })
            .HasFilter("[NumberValue] IS NOT NULL")
            .HasDatabaseName("IX_RecordFieldValues_FieldDef_NumberValue");

        builder.HasIndex(e => new { e.FieldDefinitionId, e.DateValue })
            .HasFilter("[DateValue] IS NOT NULL")
            .HasDatabaseName("IX_RecordFieldValues_FieldDef_DateValue");

        builder.HasIndex(e => new { e.FieldDefinitionId, e.OptionId })
            .HasFilter("[OptionId] IS NOT NULL")
            .HasDatabaseName("IX_RecordFieldValues_FieldDef_OptionId");

        builder.HasOne<FieldDefinition>()
            .WithMany()
            .HasForeignKey(e => e.FieldDefinitionId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasOne<FieldOption>()
            .WithMany()
            .HasForeignKey(e => e.OptionId)
            .OnDelete(DeleteBehavior.NoAction)
            .IsRequired(false);
    }
}
