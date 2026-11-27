CREATE OR ALTER VIEW [dbo].[vw_AuditTrail]
AS
SELECT 'RecordType' AS EntityType, Id AS EntityId, Name AS EntityName, CreatedAtUtc, UpdatedAtUtc FROM RecordTypes
UNION ALL
SELECT 'Record', Id, Title, CreatedAtUtc, UpdatedAtUtc FROM Records
UNION ALL
SELECT 'Document', Id, FileName, CreatedAtUtc, UpdatedAtUtc FROM Documents;
GO
