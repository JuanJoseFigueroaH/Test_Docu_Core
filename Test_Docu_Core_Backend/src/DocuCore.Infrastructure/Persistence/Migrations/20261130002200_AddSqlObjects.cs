using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocuCore.Infrastructure.Persistence.Migrations
{
    public partial class AddSqlObjects : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE [dbo].[sp_GetNextConsecutive]
                    @RecordTypeId UNIQUEIDENTIFIER,
                    @NextNumber INT OUTPUT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    UPDATE RecordCounters WITH (UPDLOCK, ROWLOCK)
                    SET LastNumber = LastNumber + 1,
                        @NextNumber = LastNumber + 1
                    WHERE RecordTypeId = @RecordTypeId;
                    IF @@ROWCOUNT = 0
                    BEGIN
                        SET @NextNumber = 1;
                        INSERT INTO RecordCounters (RecordTypeId, LastNumber)
                        VALUES (@RecordTypeId, 1);
                    END
                END
                """);

            migrationBuilder.Sql("""
                CREATE OR ALTER FUNCTION [dbo].[fn_GetRecordFieldValues](@RecordId UNIQUEIDENTIFIER)
                RETURNS TABLE AS RETURN
                (
                    SELECT rfv.RecordId, rfv.FieldDefinitionId, fd.FieldKey, fd.Name AS FieldName,
                           fd.Label AS FieldLabel, fd.DataType, fd.IsRequired,
                           rfv.TextValue, rfv.NumberValue, rfv.DateValue, rfv.OptionId,
                           fo.[Value] AS OptionValue
                    FROM RecordFieldValues rfv
                    INNER JOIN FieldDefinitions fd ON fd.Id = rfv.FieldDefinitionId
                    LEFT JOIN FieldOptions fo ON fo.Id = rfv.OptionId
                    WHERE rfv.RecordId = @RecordId AND fd.IsDeleted = 0
                )
                """);

            migrationBuilder.Sql("""
                CREATE OR ALTER VIEW [dbo].[vw_RecordSummary] AS
                SELECT r.Id AS RecordId, r.Code, r.SequenceNumber, r.Title, r.Status,
                       r.CreatedAtUtc, r.UpdatedAtUtc, r.RecordTypeVersionId,
                       rtv.VersionNumber, rtv.RecordTypeId,
                       rt.Name AS RecordTypeName, rt.Prefix, rt.IsActive AS RecordTypeIsActive
                FROM Records r
                INNER JOIN RecordTypeVersions rtv ON rtv.Id = r.RecordTypeVersionId
                INNER JOIN RecordTypes rt ON rt.Id = rtv.RecordTypeId
                """);

            migrationBuilder.Sql("""
                CREATE OR ALTER VIEW [dbo].[vw_RecordTypeConfiguration] AS
                SELECT rt.Id AS RecordTypeId, rt.Name AS RecordTypeName, rt.Prefix,
                       rt.IsActive AS RecordTypeIsActive,
                       rtv.Id AS VersionId, rtv.VersionNumber, rtv.IsActive AS VersionIsActive,
                       fd.Id AS FieldDefinitionId, fd.FieldKey, fd.Name AS FieldName,
                       fd.Label AS FieldLabel, fd.DataType, fd.IsRequired,
                       fd.DisplayOrder, fd.DefaultValue, fd.IsDeleted
                FROM RecordTypes rt
                INNER JOIN RecordTypeVersions rtv ON rtv.RecordTypeId = rt.Id
                INNER JOIN FieldDefinitions fd ON fd.RecordTypeVersionId = rtv.Id
                WHERE rt.CurrentVersionId = rtv.Id
                """);

            migrationBuilder.Sql("""
                CREATE NONCLUSTERED INDEX IX_Records_VersionId_Status_CreatedAtUtc
                ON Records (RecordTypeVersionId, Status, CreatedAtUtc DESC)
                INCLUDE (Code, SequenceNumber, Title)
                """);

            migrationBuilder.Sql("""
                CREATE NONCLUSTERED INDEX IX_RecordFieldValues_FieldDef_Number_Covering
                ON RecordFieldValues (FieldDefinitionId, NumberValue)
                INCLUDE (RecordId)
                WHERE NumberValue IS NOT NULL
                """);

            migrationBuilder.Sql("""
                CREATE NONCLUSTERED INDEX IX_RecordFieldValues_FieldDef_Text_Covering
                ON RecordFieldValues (FieldDefinitionId, TextValue)
                INCLUDE (RecordId)
                WHERE TextValue IS NOT NULL
                """);

            migrationBuilder.Sql("""
                CREATE NONCLUSTERED INDEX IX_FieldDefinitions_FieldKey_Active
                ON FieldDefinitions (FieldKey, IsDeleted)
                INCLUDE (Id, RecordTypeVersionId, DataType)
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_FieldDefinitions_FieldKey_Active ON FieldDefinitions");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_RecordFieldValues_FieldDef_Text_Covering ON RecordFieldValues");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_RecordFieldValues_FieldDef_Number_Covering ON RecordFieldValues");
            migrationBuilder.Sql("DROP INDEX IF EXISTS IX_Records_VersionId_Status_CreatedAtUtc ON Records");
            migrationBuilder.Sql("DROP VIEW IF EXISTS [dbo].[vw_RecordTypeConfiguration]");
            migrationBuilder.Sql("DROP VIEW IF EXISTS [dbo].[vw_RecordSummary]");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS [dbo].[fn_GetRecordFieldValues]");
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[sp_GetNextConsecutive]");
        }
    }
}
