using System;
using DocuCore.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace DocuCore.Infrastructure.Persistence.Migrations
{
    [DbContext(typeof(DocuCoreDbContext))]
    [Migration("20261201175740_AddRequirementC_And_DocumentStorageStatus")]
    partial class AddRequirementC_And_DocumentStorageStatus
    {
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "8.0.11")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("DocuCore.Domain.Entities.Document", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("ContentType")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<DateTime>("CreatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<string>("Description")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<string>("FileName")
                        .IsRequired()
                        .HasMaxLength(255)
                        .HasColumnType("nvarchar(255)");

                    b.Property<long>("FileSizeBytes")
                        .HasColumnType("bigint");

                    b.Property<Guid>("RecordId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("Sha256Hash")
                        .HasMaxLength(64)
                        .HasColumnType("nchar(64)")
                        .IsFixedLength();

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("StorageKey")
                        .IsRequired()
                        .HasMaxLength(1000)
                        .HasColumnType("nvarchar(1000)");

                    b.Property<string>("StorageStatus")
                        .IsRequired()
                        .ValueGeneratedOnAdd()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)")
                        .HasDefaultValue("Uploading");

                    b.Property<DateTime?>("UpdatedAtUtc")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("RecordId")
                        .HasDatabaseName("IX_Documents_RecordId");

                    b.HasIndex("Sha256Hash")
                        .HasDatabaseName("IX_Documents_Sha256Hash")
                        .HasFilter("[Sha256Hash] IS NOT NULL");

                    b.HasIndex("RecordId", "StorageStatus")
                        .HasDatabaseName("IX_Documents_RecordId_StorageStatus");

                    b.ToTable("Documents", (string)null);
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.FieldDefinition", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<DateTime>("CreatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<string>("DataType")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("DefaultValue")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("int");

                    b.Property<string>("FieldKey")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<bool>("IsDeleted")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("bit")
                        .HasDefaultValue(false);

                    b.Property<bool>("IsRequired")
                        .HasColumnType("bit");

                    b.Property<string>("Label")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(100)
                        .HasColumnType("nvarchar(100)");

                    b.Property<Guid>("RecordTypeVersionId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<DateTime?>("UpdatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<string>("ValidationPattern")
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.HasKey("Id");

                    b.HasIndex("RecordTypeVersionId", "FieldKey")
                        .IsUnique()
                        .HasDatabaseName("UX_FieldDefinitions_VersionId_FieldKey");

                    b.HasIndex("RecordTypeVersionId", "Name")
                        .IsUnique()
                        .HasDatabaseName("UX_FieldDefinitions_VersionId_Name");

                    b.ToTable("FieldDefinitions", (string)null);
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.FieldOption", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<DateTime>("CreatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<int>("DisplayOrder")
                        .HasColumnType("int");

                    b.Property<Guid>("FieldDefinitionId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<bool>("IsActive")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("bit")
                        .HasDefaultValue(true);

                    b.Property<DateTime?>("UpdatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<string>("Value")
                        .IsRequired()
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.HasKey("Id");

                    b.HasIndex("FieldDefinitionId", "Value")
                        .IsUnique()
                        .HasDatabaseName("UX_FieldOptions_FieldDefinitionId_Value");

                    b.ToTable("FieldOptions", (string)null);
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.IdempotencyRecord", b =>
                {
                    b.Property<string>("Key")
                        .HasMaxLength(256)
                        .HasColumnType("nvarchar(256)");

                    b.Property<DateTime>("CreatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("RecordId")
                        .HasColumnType("uniqueidentifier");

                    b.HasKey("Key");

                    b.HasIndex("RecordId")
                        .HasDatabaseName("IX_IdempotencyRecords_RecordId");

                    b.ToTable("IdempotencyRecords", (string)null);
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.Record", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("Code")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.Property<DateTime>("CreatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("RecordTypeVersionId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<byte[]>("RowVersion")
                        .IsConcurrencyToken()
                        .IsRequired()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("rowversion");

                    b.Property<int>("SequenceNumber")
                        .HasColumnType("int");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)");

                    b.Property<string>("Title")
                        .IsRequired()
                        .HasMaxLength(500)
                        .HasColumnType("nvarchar(500)");

                    b.Property<DateTime?>("UpdatedAtUtc")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("Code")
                        .IsUnique()
                        .HasDatabaseName("UX_Records_Code");

                    b.HasIndex("CreatedAtUtc")
                        .HasDatabaseName("IX_Records_CreatedAtUtc");

                    b.HasIndex("RecordTypeVersionId")
                        .HasDatabaseName("IX_Records_RecordTypeVersionId");

                    b.HasIndex("Status")
                        .HasDatabaseName("IX_Records_Status");

                    b.HasIndex("Title")
                        .HasDatabaseName("IX_Records_Title");

                    b.ToTable("Records", null, t =>
                        {
                            t.HasCheckConstraint("CK_Records_SequenceNumber_Positive", "[SequenceNumber] > 0");
                        });
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordCounter", b =>
                {
                    b.Property<Guid>("RecordTypeId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<int>("LastNumber")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int")
                        .HasDefaultValue(0);

                    b.Property<byte[]>("RowVersion")
                        .IsConcurrencyToken()
                        .IsRequired()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("rowversion");

                    b.HasKey("RecordTypeId");

                    b.ToTable("RecordCounters", (string)null);
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordFieldValue", b =>
                {
                    b.Property<Guid>("RecordId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<Guid>("FieldDefinitionId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<DateTime?>("DateValue")
                        .HasColumnType("date");

                    b.Property<decimal?>("NumberValue")
                        .HasColumnType("decimal(18,6)");

                    b.Property<Guid?>("OptionId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("TextValue")
                        .HasMaxLength(4000)
                        .HasColumnType("nvarchar(4000)");

                    b.HasKey("RecordId", "FieldDefinitionId");

                    b.HasIndex("OptionId");

                    b.HasIndex("FieldDefinitionId", "DateValue")
                        .HasDatabaseName("IX_RecordFieldValues_FieldDef_DateValue")
                        .HasFilter("[DateValue] IS NOT NULL");

                    b.HasIndex("FieldDefinitionId", "NumberValue")
                        .HasDatabaseName("IX_RecordFieldValues_FieldDef_NumberValue")
                        .HasFilter("[NumberValue] IS NOT NULL");

                    b.HasIndex("FieldDefinitionId", "OptionId")
                        .HasDatabaseName("IX_RecordFieldValues_FieldDef_OptionId")
                        .HasFilter("[OptionId] IS NOT NULL");

                    b.HasIndex("FieldDefinitionId", "TextValue")
                        .HasDatabaseName("IX_RecordFieldValues_FieldDef_TextValue")
                        .HasFilter("[TextValue] IS NOT NULL");

                    b.ToTable("RecordFieldValues", (string)null);
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordType", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<DateTime>("CreatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<Guid?>("CurrentVersionId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("Description")
                        .HasMaxLength(1000)
                        .HasColumnType("nvarchar(1000)");

                    b.Property<bool>("IsActive")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("bit")
                        .HasDefaultValue(true);

                    b.Property<string>("Name")
                        .IsRequired()
                        .HasMaxLength(200)
                        .HasColumnType("nvarchar(200)");

                    b.Property<string>("Prefix")
                        .IsRequired()
                        .HasMaxLength(10)
                        .HasColumnType("nvarchar(10)");

                    b.Property<byte[]>("RowVersion")
                        .IsConcurrencyToken()
                        .IsRequired()
                        .ValueGeneratedOnAddOrUpdate()
                        .HasColumnType("rowversion");

                    b.Property<DateTime?>("UpdatedAtUtc")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("IsActive")
                        .HasDatabaseName("IX_RecordTypes_IsActive");

                    b.HasIndex("Name")
                        .HasDatabaseName("IX_RecordTypes_Name");

                    b.HasIndex("Prefix")
                        .IsUnique()
                        .HasDatabaseName("UX_RecordTypes_Prefix");

                    b.ToTable("RecordTypes", (string)null);
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordTypeVersion", b =>
                {
                    b.Property<Guid>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("ChangeDescription")
                        .HasMaxLength(2000)
                        .HasColumnType("nvarchar(2000)");

                    b.Property<DateTime>("CreatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<bool>("IsActive")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("bit")
                        .HasDefaultValue(true);

                    b.Property<DateTime?>("PublishedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<Guid>("RecordTypeId")
                        .HasColumnType("uniqueidentifier");

                    b.Property<string>("Status")
                        .IsRequired()
                        .ValueGeneratedOnAdd()
                        .HasMaxLength(20)
                        .HasColumnType("nvarchar(20)")
                        .HasDefaultValue("Draft");

                    b.Property<DateTime?>("UpdatedAtUtc")
                        .HasColumnType("datetime2");

                    b.Property<int>("VersionNumber")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("RecordTypeId", "Status")
                        .HasDatabaseName("IX_RecordTypeVersions_RecordTypeId_Status");

                    b.HasIndex("RecordTypeId", "VersionNumber")
                        .IsUnique()
                        .HasDatabaseName("UX_RecordTypeVersions_RecordTypeId_VersionNumber");

                    b.ToTable("RecordTypeVersions", (string)null);
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.Document", b =>
                {
                    b.HasOne("DocuCore.Domain.Entities.Record", null)
                        .WithMany("Documents")
                        .HasForeignKey("RecordId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.FieldDefinition", b =>
                {
                    b.HasOne("DocuCore.Domain.Entities.RecordTypeVersion", null)
                        .WithMany("FieldDefinitions")
                        .HasForeignKey("RecordTypeVersionId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.FieldOption", b =>
                {
                    b.HasOne("DocuCore.Domain.Entities.FieldDefinition", null)
                        .WithMany("Options")
                        .HasForeignKey("FieldDefinitionId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordCounter", b =>
                {
                    b.HasOne("DocuCore.Domain.Entities.RecordType", null)
                        .WithOne("Counter")
                        .HasForeignKey("DocuCore.Domain.Entities.RecordCounter", "RecordTypeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordFieldValue", b =>
                {
                    b.HasOne("DocuCore.Domain.Entities.FieldDefinition", null)
                        .WithMany()
                        .HasForeignKey("FieldDefinitionId")
                        .OnDelete(DeleteBehavior.NoAction)
                        .IsRequired();

                    b.HasOne("DocuCore.Domain.Entities.FieldOption", null)
                        .WithMany()
                        .HasForeignKey("OptionId")
                        .OnDelete(DeleteBehavior.NoAction);

                    b.HasOne("DocuCore.Domain.Entities.Record", null)
                        .WithMany("FieldValues")
                        .HasForeignKey("RecordId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordTypeVersion", b =>
                {
                    b.HasOne("DocuCore.Domain.Entities.RecordType", null)
                        .WithMany("Versions")
                        .HasForeignKey("RecordTypeId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.FieldDefinition", b =>
                {
                    b.Navigation("Options");
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.Record", b =>
                {
                    b.Navigation("Documents");

                    b.Navigation("FieldValues");
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordType", b =>
                {
                    b.Navigation("Counter");

                    b.Navigation("Versions");
                });

            modelBuilder.Entity("DocuCore.Domain.Entities.RecordTypeVersion", b =>
                {
                    b.Navigation("FieldDefinitions");
                });
#pragma warning restore 612, 618
        }
    }
}
