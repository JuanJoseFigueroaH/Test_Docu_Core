SET NOCOUNT ON;

DECLARE @EmpTypeId UNIQUEIDENTIFIER = 'A1000000-0000-0000-0000-000000000001';
DECLARE @EmpVersionId UNIQUEIDENTIFIER = 'B1000000-0000-0000-0000-000000000001';

DECLARE @FldName UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000001';
DECLARE @FldEmpId UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000002';
DECLARE @FldDept UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000003';
DECLARE @FldPosition UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000004';
DECLARE @FldStartDate UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000005';
DECLARE @FldSalary UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000006';
DECLARE @FldContract UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000007';
DECLARE @FldActive UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000008';
DECLARE @FldNotes UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000009';

IF NOT EXISTS (SELECT 1 FROM RecordTypes WHERE Id = @EmpTypeId)
BEGIN
    PRINT 'ERROR: EMP record type not found. Run init-db.sql seed first.';
    RETURN;
END

DECLARE @DeptOptions TABLE (Id UNIQUEIDENTIFIER, Val NVARCHAR(200), Idx INT IDENTITY(1,1));
INSERT INTO @DeptOptions (Id, Val)
SELECT Id, Value FROM FieldOptions WHERE FieldDefinitionId = @FldDept ORDER BY DisplayOrder;

DECLARE @ContractOptions TABLE (Id UNIQUEIDENTIFIER, Val NVARCHAR(200), Idx INT IDENTITY(1,1));
INSERT INTO @ContractOptions (Id, Val)
SELECT Id, Value FROM FieldOptions WHERE FieldDefinitionId = @FldContract ORDER BY DisplayOrder;

DECLARE @DeptCount INT = (SELECT COUNT(*) FROM @DeptOptions);
DECLARE @ContractCount INT = (SELECT COUNT(*) FROM @ContractOptions);

DECLARE @ExistingCount INT;
SELECT @ExistingCount = COUNT(*)
FROM Records r
INNER JOIN RecordTypeVersions rtv ON rtv.Id = r.RecordTypeVersionId
WHERE rtv.RecordTypeId = @EmpTypeId;

IF @ExistingCount >= 200000
BEGIN
    PRINT 'Already have ' + CAST(@ExistingCount AS NVARCHAR(20)) + ' EMP records. Skipping load.';
    RETURN;
END

DECLARE @ToInsert INT = 200000 - @ExistingCount;
PRINT 'Existing EMP records: ' + CAST(@ExistingCount AS NVARCHAR(20));
PRINT 'Records to insert: ' + CAST(@ToInsert AS NVARCHAR(20));
PRINT 'Starting bulk load at ' + CONVERT(NVARCHAR(30), GETUTCDATE(), 121);

DECLARE @CurrentMax INT;
SELECT @CurrentMax = ISNULL(MAX(SequenceNumber), 0) FROM Records r
INNER JOIN RecordTypeVersions rtv ON rtv.Id = r.RecordTypeVersionId
WHERE rtv.RecordTypeId = @EmpTypeId;

UPDATE RecordCounters SET LastNumber = @CurrentMax WHERE RecordTypeId = @EmpTypeId;

DECLARE @FirstNames TABLE (Idx INT IDENTITY(1,1), Val NVARCHAR(50));
INSERT INTO @FirstNames (Val) VALUES
('Carlos'),('María'),('Juan'),('Ana'),('Pedro'),('Laura'),('Diego'),('Sofía'),
('Andrés'),('Camila'),('Santiago'),('Valentina'),('Miguel'),('Isabella'),('Daniel'),
('Lucía'),('Alejandro'),('Gabriela'),('Fernando'),('Paula');

DECLARE @LastNames TABLE (Idx INT IDENTITY(1,1), Val NVARCHAR(50));
INSERT INTO @LastNames (Val) VALUES
('García'),('Rodríguez'),('Martínez'),('López'),('González'),('Hernández'),('Pérez'),
('Sánchez'),('Ramírez'),('Torres'),('Flores'),('Rivera'),('Gómez'),('Díaz'),('Reyes'),
('Cruz'),('Morales'),('Ortiz'),('Gutiérrez'),('Ruiz');

DECLARE @Positions TABLE (Idx INT IDENTITY(1,1), Val NVARCHAR(100));
INSERT INTO @Positions (Val) VALUES
('Desarrollador Senior'),('Analista de Datos'),('Gerente de Proyecto'),
('Diseñador UX'),('Ingeniero DevOps'),('Arquitecto de Software'),
('QA Lead'),('Scrum Master'),('Product Owner'),('Director Técnico');

DECLARE @NameCount INT = (SELECT COUNT(*) FROM @FirstNames);
DECLARE @LastCount INT = (SELECT COUNT(*) FROM @LastNames);
DECLARE @PosCount INT = (SELECT COUNT(*) FROM @Positions);

DECLARE @BatchSize INT = 5000;
DECLARE @Inserted INT = 0;
DECLARE @BatchStart DATETIME2;

WHILE @Inserted < @ToInsert
BEGIN
    SET @BatchStart = GETUTCDATE();
    DECLARE @ThisBatch INT = CASE WHEN @ToInsert - @Inserted < @BatchSize THEN @ToInsert - @Inserted ELSE @BatchSize END;

    BEGIN TRANSACTION;

    DECLARE @StartSeq INT;
    UPDATE RecordCounters WITH (UPDLOCK, ROWLOCK)
    SET LastNumber = LastNumber + @ThisBatch,
        @StartSeq = LastNumber + 1
    WHERE RecordTypeId = @EmpTypeId;

    ;WITH Nums AS (
        SELECT TOP (@ThisBatch) ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS N
        FROM sys.objects a CROSS JOIN sys.objects b
    )
    INSERT INTO Records (Id, RecordTypeVersionId, Code, SequenceNumber, Title, Status, CreatedAtUtc)
    SELECT
        NEWID(),
        @EmpVersionId,
        'EMP-' + RIGHT('000000' + CAST(@StartSeq + N AS NVARCHAR(10)), 6),
        @StartSeq + N,
        'Expediente Empleado ' + CAST(@StartSeq + N AS NVARCHAR(10)),
        'Draft',
        DATEADD(SECOND, -(N * 15), GETUTCDATE())
    FROM Nums;

    ;WITH NewRecords AS (
        SELECT r.Id AS RecordId, r.SequenceNumber AS SN
        FROM Records r
        WHERE r.RecordTypeVersionId = @EmpVersionId
          AND r.SequenceNumber >= @StartSeq
          AND r.SequenceNumber < @StartSeq + @ThisBatch
    )
    INSERT INTO RecordFieldValues (Id, RecordId, FieldDefinitionId, TextValue, NumberValue, DateValue, OptionId, CreatedAtUtc)
    SELECT
        NEWID(), nr.RecordId, @FldName,
        fn.Val + ' ' + ln.Val,
        NULL, NULL, NULL, GETUTCDATE()
    FROM NewRecords nr
    CROSS APPLY (SELECT Val FROM @FirstNames WHERE Idx = (nr.SN % @NameCount) + 1) fn
    CROSS APPLY (SELECT Val FROM @LastNames WHERE Idx = (nr.SN % @LastCount) + 1) ln
    UNION ALL
    SELECT
        NEWID(), nr.RecordId, @FldEmpId,
        RIGHT('000000000' + CAST(1000000 + nr.SN AS NVARCHAR(12)), 10),
        NULL, NULL, NULL, GETUTCDATE()
    FROM NewRecords nr
    UNION ALL
    SELECT
        NEWID(), nr.RecordId, @FldDept,
        NULL, NULL, NULL,
        (SELECT Id FROM @DeptOptions WHERE Idx = (nr.SN % @DeptCount) + 1),
        GETUTCDATE()
    FROM NewRecords nr
    UNION ALL
    SELECT
        NEWID(), nr.RecordId, @FldPosition,
        p.Val,
        NULL, NULL, NULL, GETUTCDATE()
    FROM NewRecords nr
    CROSS APPLY (SELECT Val FROM @Positions WHERE Idx = (nr.SN % @PosCount) + 1) p
    UNION ALL
    SELECT
        NEWID(), nr.RecordId, @FldStartDate,
        NULL, NULL,
        DATEADD(DAY, -(nr.SN % 3650), GETUTCDATE()),
        NULL, GETUTCDATE()
    FROM NewRecords nr
    UNION ALL
    SELECT
        NEWID(), nr.RecordId, @FldSalary,
        NULL,
        CAST(2000000 + (nr.SN % 15000000) AS DECIMAL(18,2)),
        NULL, NULL, GETUTCDATE()
    FROM NewRecords nr
    UNION ALL
    SELECT
        NEWID(), nr.RecordId, @FldContract,
        NULL, NULL, NULL,
        (SELECT Id FROM @ContractOptions WHERE Idx = (nr.SN % @ContractCount) + 1),
        GETUTCDATE()
    FROM NewRecords nr
    UNION ALL
    SELECT
        NEWID(), nr.RecordId, @FldActive,
        CASE WHEN nr.SN % 10 = 0 THEN 'false' ELSE 'true' END,
        NULL, NULL, NULL, GETUTCDATE()
    FROM NewRecords nr;

    COMMIT TRANSACTION;

    SET @Inserted = @Inserted + @ThisBatch;

    DECLARE @ElapsedMs INT = DATEDIFF(MILLISECOND, @BatchStart, GETUTCDATE());
    PRINT 'Batch complete: ' + CAST(@Inserted AS NVARCHAR(10)) + '/' + CAST(@ToInsert AS NVARCHAR(10))
        + ' (' + CAST(@ElapsedMs AS NVARCHAR(10)) + 'ms)';
END

PRINT '';
PRINT '=== Load complete: ' + CAST(@ToInsert AS NVARCHAR(10)) + ' records inserted ===';
PRINT 'Finished at ' + CONVERT(NVARCHAR(30), GETUTCDATE(), 121);

SELECT COUNT(*) AS TotalEmpRecords
FROM Records r
INNER JOIN RecordTypeVersions rtv ON rtv.Id = r.RecordTypeVersionId
WHERE rtv.RecordTypeId = @EmpTypeId;
GO
