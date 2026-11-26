using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocuCore.Infrastructure.Persistence.Migrations
{
    public partial class AddRequirementB : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RFV_FieldDef_Number_Record')
                CREATE NONCLUSTERED INDEX IX_RFV_FieldDef_Number_Record
                ON RecordFieldValues (FieldDefinitionId, NumberValue, RecordId)
                WHERE NumberValue IS NOT NULL
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RFV_FieldDef_Date_Record')
                CREATE NONCLUSTERED INDEX IX_RFV_FieldDef_Date_Record
                ON RecordFieldValues (FieldDefinitionId, DateValue, RecordId)
                WHERE DateValue IS NOT NULL
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RFV_FieldDef_Text_Record')
                CREATE NONCLUSTERED INDEX IX_RFV_FieldDef_Text_Record
                ON RecordFieldValues (FieldDefinitionId, TextValue, RecordId)
                WHERE TextValue IS NOT NULL
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RFV_FieldDef_Option_Record')
                CREATE NONCLUSTERED INDEX IX_RFV_FieldDef_Option_Record
                ON RecordFieldValues (FieldDefinitionId, OptionId, RecordId)
                WHERE OptionId IS NOT NULL
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RecordTypeVersions_RecordTypeId')
                CREATE NONCLUSTERED INDEX IX_RecordTypeVersions_RecordTypeId
                ON RecordTypeVersions (RecordTypeId)
                INCLUDE (Id)
                """);

            migrationBuilder.Sql("""
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Records_VersionId_Covering')
                CREATE NONCLUSTERED INDEX IX_Records_VersionId_Covering
                ON Records (RecordTypeVersionId)
                INCLUDE (Id, Code, SequenceNumber, Title, Status, CreatedAtUtc)
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_Records_VersionId_Covering ON Records");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_RecordTypeVersions_RecordTypeId ON RecordTypeVersions");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_RFV_FieldDef_Option_Record ON RecordFieldValues");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_RFV_FieldDef_Text_Record ON RecordFieldValues");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_RFV_FieldDef_Date_Record ON RecordFieldValues");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_RFV_FieldDef_Number_Record ON RecordFieldValues");
        }
    }
}
