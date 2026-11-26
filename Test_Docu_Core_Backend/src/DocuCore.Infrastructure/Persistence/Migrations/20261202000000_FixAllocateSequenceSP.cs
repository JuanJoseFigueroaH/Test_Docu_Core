using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DocuCore.Infrastructure.Persistence.Migrations
{
    public partial class FixAllocateSequenceSP : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE [dbo].[usp_AllocateRecordSequence]
                    @RecordTypeId UNIQUEIDENTIFIER,
                    @NextNumber INT OUTPUT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;

                    DECLARE @OutputTable TABLE (NewLastNumber INT);

                    UPDATE RecordCounters WITH (UPDLOCK, ROWLOCK)
                    SET LastNumber = LastNumber + 1
                    OUTPUT inserted.LastNumber INTO @OutputTable
                    WHERE RecordTypeId = @RecordTypeId;

                    IF @@ROWCOUNT = 1
                    BEGIN
                        SELECT @NextNumber = NewLastNumber FROM @OutputTable;
                    END
                    ELSE
                    BEGIN
                        SET @NextNumber = 1;
                        INSERT INTO RecordCounters (RecordTypeId, LastNumber)
                        VALUES (@RecordTypeId, 1);
                    END
                END
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR ALTER PROCEDURE [dbo].[usp_AllocateRecordSequence]
                    @RecordTypeId UNIQUEIDENTIFIER,
                    @NextNumber INT OUTPUT
                AS
                BEGIN
                    SET NOCOUNT ON;
                    SET XACT_ABORT ON;
                    UPDATE RecordCounters WITH (UPDLOCK, ROWLOCK)
                    SET LastNumber = LastNumber + 1
                    WHERE RecordTypeId = @RecordTypeId;
                    IF @@ROWCOUNT = 1
                    BEGIN
                        SELECT @NextNumber = LastNumber
                        FROM RecordCounters WITH (NOLOCK)
                        WHERE RecordTypeId = @RecordTypeId;
                    END
                    ELSE
                    BEGIN
                        SET @NextNumber = 1;
                        INSERT INTO RecordCounters (RecordTypeId, LastNumber)
                        VALUES (@RecordTypeId, 1);
                    END
                END
                """);
        }
    }
}
