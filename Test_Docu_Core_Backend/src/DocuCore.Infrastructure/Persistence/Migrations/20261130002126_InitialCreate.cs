using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocuCore.Infrastructure.Persistence.Migrations
{
    public partial class InitialCreate : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordTypeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    SequenceNumber = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Records", x => x.Id);
                    table.CheckConstraint("CK_Records_SequenceNumber_Positive", "[SequenceNumber] > 0");
                });

            migrationBuilder.CreateTable(
                name: "RecordTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Prefix = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CurrentVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecordTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Sha256Hash = table.Column<string>(type: "nchar(64)", fixedLength: true, maxLength: 64, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Documents_Records_RecordId",
                        column: x => x.RecordId,
                        principalTable: "Records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecordCounters",
                columns: table => new
                {
                    RecordTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LastNumber = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecordCounters", x => x.RecordTypeId);
                    table.ForeignKey(
                        name: "FK_RecordCounters_RecordTypes_RecordTypeId",
                        column: x => x.RecordTypeId,
                        principalTable: "RecordTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecordTypeVersions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordTypeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    VersionNumber = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecordTypeVersions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RecordTypeVersions_RecordTypes_RecordTypeId",
                        column: x => x.RecordTypeId,
                        principalTable: "RecordTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FieldDefinitions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RecordTypeVersionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FieldKey = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DataType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IsRequired = table.Column<bool>(type: "bit", nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    DefaultValue = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ValidationPattern = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false, defaultValue: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldDefinitions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FieldDefinitions_RecordTypeVersions_RecordTypeVersionId",
                        column: x => x.RecordTypeVersionId,
                        principalTable: "RecordTypeVersions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "FieldOptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FieldDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FieldOptions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_FieldOptions_FieldDefinitions_FieldDefinitionId",
                        column: x => x.FieldDefinitionId,
                        principalTable: "FieldDefinitions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RecordFieldValues",
                columns: table => new
                {
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FieldDefinitionId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TextValue = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                    NumberValue = table.Column<decimal>(type: "decimal(18,6)", nullable: true),
                    DateValue = table.Column<DateTime>(type: "date", nullable: true),
                    OptionId = table.Column<Guid>(type: "uniqueidentifier", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RecordFieldValues", x => new { x.RecordId, x.FieldDefinitionId });
                    table.ForeignKey(
                        name: "FK_RecordFieldValues_FieldDefinitions_FieldDefinitionId",
                        column: x => x.FieldDefinitionId,
                        principalTable: "FieldDefinitions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecordFieldValues_FieldOptions_OptionId",
                        column: x => x.OptionId,
                        principalTable: "FieldOptions",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RecordFieldValues_Records_RecordId",
                        column: x => x.RecordId,
                        principalTable: "Records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Documents_RecordId",
                table: "Documents",
                column: "RecordId");

            migrationBuilder.CreateIndex(
                name: "IX_Documents_Sha256Hash",
                table: "Documents",
                column: "Sha256Hash",
                filter: "[Sha256Hash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_FieldDefinitions_VersionId_FieldKey",
                table: "FieldDefinitions",
                columns: new[] { "RecordTypeVersionId", "FieldKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_FieldDefinitions_VersionId_Name",
                table: "FieldDefinitions",
                columns: new[] { "RecordTypeVersionId", "Name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_FieldOptions_FieldDefinitionId_Value",
                table: "FieldOptions",
                columns: new[] { "FieldDefinitionId", "Value" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecordFieldValues_FieldDef_DateValue",
                table: "RecordFieldValues",
                columns: new[] { "FieldDefinitionId", "DateValue" },
                filter: "[DateValue] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RecordFieldValues_FieldDef_NumberValue",
                table: "RecordFieldValues",
                columns: new[] { "FieldDefinitionId", "NumberValue" },
                filter: "[NumberValue] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RecordFieldValues_FieldDef_OptionId",
                table: "RecordFieldValues",
                columns: new[] { "FieldDefinitionId", "OptionId" },
                filter: "[OptionId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RecordFieldValues_FieldDef_TextValue",
                table: "RecordFieldValues",
                columns: new[] { "FieldDefinitionId", "TextValue" },
                filter: "[TextValue] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RecordFieldValues_OptionId",
                table: "RecordFieldValues",
                column: "OptionId");

            migrationBuilder.CreateIndex(
                name: "IX_Records_CreatedAtUtc",
                table: "Records",
                column: "CreatedAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_Records_RecordTypeVersionId",
                table: "Records",
                column: "RecordTypeVersionId");

            migrationBuilder.CreateIndex(
                name: "IX_Records_Status",
                table: "Records",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_Records_Title",
                table: "Records",
                column: "Title");

            migrationBuilder.CreateIndex(
                name: "UX_Records_Code",
                table: "Records",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RecordTypes_IsActive",
                table: "RecordTypes",
                column: "IsActive");

            migrationBuilder.CreateIndex(
                name: "IX_RecordTypes_Name",
                table: "RecordTypes",
                column: "Name");

            migrationBuilder.CreateIndex(
                name: "UX_RecordTypes_Prefix",
                table: "RecordTypes",
                column: "Prefix",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "UX_RecordTypeVersions_RecordTypeId_VersionNumber",
                table: "RecordTypeVersions",
                columns: new[] { "RecordTypeId", "VersionNumber" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Documents");

            migrationBuilder.DropTable(
                name: "RecordCounters");

            migrationBuilder.DropTable(
                name: "RecordFieldValues");

            migrationBuilder.DropTable(
                name: "FieldOptions");

            migrationBuilder.DropTable(
                name: "Records");

            migrationBuilder.DropTable(
                name: "FieldDefinitions");

            migrationBuilder.DropTable(
                name: "RecordTypeVersions");

            migrationBuilder.DropTable(
                name: "RecordTypes");
        }
    }
}
