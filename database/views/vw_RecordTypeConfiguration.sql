CREATE OR ALTER VIEW [dbo].[vw_RecordTypeConfiguration]
AS
SELECT
    rt.Id AS RecordTypeId,
    rt.Name AS RecordTypeName,
    rt.Prefix,
    rt.IsActive AS RecordTypeIsActive,
    rtv.Id AS VersionId,
    rtv.VersionNumber,
    rtv.IsActive AS VersionIsActive,
    fd.Id AS FieldDefinitionId,
    fd.FieldKey,
    fd.Name AS FieldName,
    fd.Label AS FieldLabel,
    fd.DataType,
    fd.IsRequired,
    fd.DisplayOrder,
    fd.DefaultValue,
    fd.IsDeleted
FROM RecordTypes rt
INNER JOIN RecordTypeVersions rtv ON rtv.RecordTypeId = rt.Id
INNER JOIN FieldDefinitions fd ON fd.RecordTypeVersionId = rtv.Id
WHERE rt.CurrentVersionId = rtv.Id;
GO
