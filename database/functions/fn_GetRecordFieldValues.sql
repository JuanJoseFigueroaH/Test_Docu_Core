CREATE OR ALTER FUNCTION [dbo].[fn_GetRecordFieldValues]
(
    @RecordId UNIQUEIDENTIFIER
)
RETURNS TABLE
AS
RETURN
(
    SELECT
        rfv.RecordId,
        rfv.FieldDefinitionId,
        fd.FieldKey,
        fd.Name AS FieldName,
        fd.Label AS FieldLabel,
        fd.DataType,
        fd.IsRequired,
        rfv.TextValue,
        rfv.NumberValue,
        rfv.DateValue,
        rfv.OptionId,
        fo.[Value] AS OptionValue
    FROM RecordFieldValues rfv
    INNER JOIN FieldDefinitions fd ON fd.Id = rfv.FieldDefinitionId
    LEFT JOIN FieldOptions fo ON fo.Id = rfv.OptionId
    WHERE rfv.RecordId = @RecordId
      AND fd.IsDeleted = 0
);
GO
