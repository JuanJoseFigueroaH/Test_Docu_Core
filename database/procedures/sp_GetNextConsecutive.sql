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
GO

CREATE OR ALTER PROCEDURE [dbo].[sp_GetNextConsecutive]
    @RecordTypeId UNIQUEIDENTIFIER,
    @NextNumber INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    EXEC [dbo].[usp_AllocateRecordSequence] @RecordTypeId, @NextNumber OUTPUT;
END
GO
