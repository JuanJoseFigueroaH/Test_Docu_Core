using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocuCore.Infrastructure.Persistence.Migrations
{
    public partial class AddRequirementA : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "IdempotencyRecords",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    RecordId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IdempotencyRecords", x => x.Key);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IdempotencyRecords_RecordId",
                table: "IdempotencyRecords",
                column: "RecordId");

            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE [dbo].[usp_AllocateRecordSequence]
                    @RecordTypeId UNIQUEIDENTIFIER,
                    @NextNumber INT OUTPUT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;

                    -- Atomic increment with row-level lock held until caller commits
                    UPDATE RecordCounters WITH (UPDLOCK, ROWLOCK)
                    SET LastNumber = LastNumber + 1
                    WHERE RecordTypeId = @RecordTypeId;

                    IF @@ROWCOUNT = 1
                    BEGIN
                        -- Read the incremented value
                        SELECT @NextNumber = LastNumber
                        FROM RecordCounters WITH (NOLOCK)
                        WHERE RecordTypeId = @RecordTypeId;
                    END
                    ELSE
                    BEGIN
                        -- First record for this type: insert counter starting at 1
                        SET @NextNumber = 1;
                        INSERT INTO RecordCounters (RecordTypeId, LastNumber)
                        VALUES (@RecordTypeId, 1);
                    END
                END
                """);

            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE [dbo].[sp_GetNextConsecutive]
                    @RecordTypeId UNIQUEIDENTIFIER,
                    @NextNumber INT OUTPUT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    EXEC [dbo].[usp_AllocateRecordSequence] @RecordTypeId, @NextNumber OUTPUT;
                END
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP PROCEDURE IF EXISTS [dbo].[usp_AllocateRecordSequence]");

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

            migrationBuilder.DropTable(name: "IdempotencyRecords");
        }
    }
}
