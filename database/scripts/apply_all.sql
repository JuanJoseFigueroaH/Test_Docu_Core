PRINT '=== Applying stored procedures ===';
:r ../procedures/sp_GetNextConsecutive.sql
:r ../procedures/sp_CreateRecordWithConsecutive.sql

PRINT '=== Applying functions ===';
:r ../functions/fn_GetRecordFieldValues.sql
:r ../functions/fn_SearchRecordsByDynamicFields.sql

PRINT '=== Applying views ===';
:r ../views/vw_RecordSummary.sql
:r ../views/vw_RecordTypeConfiguration.sql
:r ../views/vw_AuditTrail.sql

PRINT '=== Applying performance indexes ===';
:r ../indexes/idx_performance.sql

PRINT '=== Applying seed data ===';
:r ../seeds/seed_RecordTypes.sql

PRINT '=== All database objects applied successfully ===';
GO
