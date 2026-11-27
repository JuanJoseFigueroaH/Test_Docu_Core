CREATE OR ALTER PROCEDURE [dbo].[sp_CreateRecordWithConsecutive]
    @RecordId UNIQUEIDENTIFIER,
    @RecordTypeId UNIQUEIDENTIFIER,
    @RecordTypeVersionId UNIQUEIDENTIFIER,
    @Prefix NVARCHAR(10),
    @Title NVARCHAR(500),
    @Code NVARCHAR(50) OUTPUT,
    @SequenceNumber INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    BEGIN TRANSACTION;

    UPDATE RecordCounters WITH (UPDLOCK, ROWLOCK)
    SET LastNumber = LastNumber + 1,
        @SequenceNumber = LastNumber + 1
    WHERE RecordTypeId = @RecordTypeId;

    IF @@ROWCOUNT = 0
    BEGIN
        SET @SequenceNumber = 1;
        INSERT INTO RecordCounters (RecordTypeId, LastNumber)
        VALUES (@RecordTypeId, 1);
    END

    SET @Code = @Prefix + '-' + RIGHT('000000' + CAST(@SequenceNumber AS NVARCHAR(10)), 6);

    INSERT INTO Records (Id, RecordTypeVersionId, Code, SequenceNumber, Title, Status, CreatedAtUtc)
    VALUES (@RecordId, @RecordTypeVersionId, @Code, @SequenceNumber, @Title, 'Draft', GETUTCDATE());

    COMMIT TRANSACTION;
END
GO
