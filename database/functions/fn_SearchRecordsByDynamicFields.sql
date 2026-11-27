CREATE OR ALTER FUNCTION [dbo].[fn_SearchRecordsByDynamicFields]
(
    @RecordTypeId UNIQUEIDENTIFIER,
    @FieldKey NVARCHAR(100),
    @TextFilter NVARCHAR(4000) = NULL,
    @NumberFilterMin DECIMAL(18,6) = NULL,
    @NumberFilterMax DECIMAL(18,6) = NULL,
    @DateFilter DATE = NULL
)
RETURNS TABLE
AS
RETURN
(
    SELECT DISTINCT
        r.Id AS RecordId,
        r.Code,
        r.SequenceNumber,
        r.Title,
        r.Status,
        r.CreatedAtUtc
    FROM Records r
    INNER JOIN RecordTypeVersions rtv ON rtv.Id = r.RecordTypeVersionId
    INNER JOIN RecordFieldValues rfv ON rfv.RecordId = r.Id
    INNER JOIN FieldDefinitions fd ON fd.Id = rfv.FieldDefinitionId
    WHERE rtv.RecordTypeId = @RecordTypeId
      AND fd.FieldKey = @FieldKey
      AND fd.IsDeleted = 0
      AND (
          (@TextFilter IS NOT NULL AND rfv.TextValue LIKE '%' + @TextFilter + '%')
          OR (@NumberFilterMin IS NOT NULL AND rfv.NumberValue >= @NumberFilterMin)
          OR (@NumberFilterMax IS NOT NULL AND rfv.NumberValue <= @NumberFilterMax)
          OR (@DateFilter IS NOT NULL AND rfv.DateValue = @DateFilter)
      )
);
GO
