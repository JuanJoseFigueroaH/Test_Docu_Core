CREATE OR ALTER VIEW [dbo].[vw_RecordSummary]
AS
SELECT
    r.Id AS RecordId,
    r.Code,
    r.SequenceNumber,
    r.Title,
    r.Status,
    r.CreatedAtUtc,
    r.UpdatedAtUtc,
    r.RecordTypeVersionId,
    rtv.VersionNumber,
    rtv.RecordTypeId,
    rt.Name AS RecordTypeName,
    rt.Prefix,
    rt.IsActive AS RecordTypeIsActive
FROM Records r
INNER JOIN RecordTypeVersions rtv ON rtv.Id = r.RecordTypeVersionId
INNER JOIN RecordTypes rt ON rt.Id = rtv.RecordTypeId;
GO
