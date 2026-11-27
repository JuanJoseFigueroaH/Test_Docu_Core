CREATE NONCLUSTERED INDEX IX_Records_VersionId_Status_CreatedAtUtc
ON Records (RecordTypeVersionId, Status, CreatedAtUtc DESC)
INCLUDE (Code, SequenceNumber, Title);
GO

CREATE NONCLUSTERED INDEX IX_RecordFieldValues_FieldDef_Number_Covering
ON RecordFieldValues (FieldDefinitionId, NumberValue)
INCLUDE (RecordId)
WHERE NumberValue IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX IX_RecordFieldValues_FieldDef_Text_Covering
ON RecordFieldValues (FieldDefinitionId, TextValue)
INCLUDE (RecordId)
WHERE TextValue IS NOT NULL;
GO

CREATE NONCLUSTERED INDEX IX_FieldDefinitions_FieldKey_Active
ON FieldDefinitions (FieldKey, IsDeleted)
INCLUDE (Id, RecordTypeVersionId, DataType);
GO
