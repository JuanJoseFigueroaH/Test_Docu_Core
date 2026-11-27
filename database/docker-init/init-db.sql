SET NOCOUNT ON;
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
PRINT '=== DocuCore: Applying database objects ===';

PRINT '  → usp_AllocateRecordSequence';
GO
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

PRINT '  → sp_GetNextConsecutive (wrapper)';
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

PRINT '  → sp_CreateRecordWithConsecutive';
GO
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

PRINT '  → fn_GetRecordFieldValues';
GO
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

PRINT '  → fn_SearchRecordsByDynamicFields';
GO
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

PRINT '  → vw_RecordSummary';
GO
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

PRINT '  → vw_RecordTypeConfiguration';
GO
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

PRINT '  → vw_AuditTrail';
GO
CREATE OR ALTER VIEW [dbo].[vw_AuditTrail]
AS
SELECT 'RecordType' AS EntityType, Id AS EntityId, Name AS EntityName, CreatedAtUtc, UpdatedAtUtc FROM RecordTypes
UNION ALL
SELECT 'Record', Id, Title, CreatedAtUtc, UpdatedAtUtc FROM Records
UNION ALL
SELECT 'Document', Id, FileName, CreatedAtUtc, UpdatedAtUtc FROM Documents;
GO

PRINT '  → Performance indexes';
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Records_VersionId_Status_CreatedAtUtc' AND object_id = OBJECT_ID('Records'))
    CREATE NONCLUSTERED INDEX IX_Records_VersionId_Status_CreatedAtUtc
    ON Records (RecordTypeVersionId, Status, CreatedAtUtc DESC)
    INCLUDE (Code, SequenceNumber, Title);

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RecordFieldValues_FieldDef_Number_Covering' AND object_id = OBJECT_ID('RecordFieldValues'))
    CREATE NONCLUSTERED INDEX IX_RecordFieldValues_FieldDef_Number_Covering
    ON RecordFieldValues (FieldDefinitionId, NumberValue)
    INCLUDE (RecordId)
    WHERE NumberValue IS NOT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_RecordFieldValues_FieldDef_Text_Covering' AND object_id = OBJECT_ID('RecordFieldValues'))
    CREATE NONCLUSTERED INDEX IX_RecordFieldValues_FieldDef_Text_Covering
    ON RecordFieldValues (FieldDefinitionId, TextValue)
    INCLUDE (RecordId)
    WHERE TextValue IS NOT NULL;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_FieldDefinitions_FieldKey_Active' AND object_id = OBJECT_ID('FieldDefinitions'))
    CREATE NONCLUSTERED INDEX IX_FieldDefinitions_FieldKey_Active
    ON FieldDefinitions (FieldKey, IsDeleted)
    INCLUDE (Id, RecordTypeVersionId, DataType);
GO

PRINT '  → Seed data';
GO

DECLARE @EmpTypeId UNIQUEIDENTIFIER = 'A1000000-0000-0000-0000-000000000001';
DECLARE @EmpVersionId UNIQUEIDENTIFIER = 'B1000000-0000-0000-0000-000000000001';
DECLARE @VenTypeId UNIQUEIDENTIFIER = 'A2000000-0000-0000-0000-000000000002';
DECLARE @VenVersionId UNIQUEIDENTIFIER = 'B2000000-0000-0000-0000-000000000002';

DECLARE @EmpFieldEmployeeName UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000001';
DECLARE @EmpFieldEmployeeId UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000002';
DECLARE @EmpFieldDepartment UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000003';
DECLARE @EmpFieldPosition UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000004';
DECLARE @EmpFieldStartDate UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000005';
DECLARE @EmpFieldSalary UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000006';
DECLARE @EmpFieldContractType UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000007';
DECLARE @EmpFieldIsActive UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000008';
DECLARE @EmpFieldNotes UNIQUEIDENTIFIER = 'C1000000-0000-0000-0000-000000000009';

DECLARE @VenFieldPropertyAddress UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000001';
DECLARE @VenFieldPropertyType UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000002';
DECLARE @VenFieldSalePrice UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000003';
DECLARE @VenFieldArea UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000004';
DECLARE @VenFieldSaleDate UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000005';
DECLARE @VenFieldBuyerName UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000006';
DECLARE @VenFieldSellerName UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000007';
DECLARE @VenFieldPaymentMethod UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000008';
DECLARE @VenFieldHasParking UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-000000000009';
DECLARE @VenFieldNotes UNIQUEIDENTIFIER = 'C2000000-0000-0000-0000-00000000000A';

DECLARE @Now DATETIME2 = GETUTCDATE();

IF NOT EXISTS (SELECT 1 FROM RecordTypes WHERE Id = @EmpTypeId)
BEGIN
    PRINT '    Seeding EMP record type...';

    INSERT INTO RecordTypes (Id, Name, Prefix, Description, IsActive, CurrentVersionId, CreatedAtUtc)
    VALUES (@EmpTypeId, 'Historia Laboral de Empleado', 'EMP',
            'Expediente de historia laboral con datos del empleado, cargo, salario y tipo de contrato.',
            1, @EmpVersionId, @Now);

    INSERT INTO RecordCounters (RecordTypeId, LastNumber)
    VALUES (@EmpTypeId, 0);

    INSERT INTO RecordTypeVersions (Id, RecordTypeId, VersionNumber, IsActive, Status, CreatedAtUtc, PublishedAtUtc)
    VALUES (@EmpVersionId, @EmpTypeId, 1, 1, 'Published', @Now, @Now);

    INSERT INTO FieldDefinitions (Id, RecordTypeVersionId, FieldKey, Name, Label, DataType, IsRequired, DisplayOrder, DefaultValue, ValidationPattern, IsDeleted, CreatedAtUtc) VALUES
    (@EmpFieldEmployeeName, @EmpVersionId, 'employee_name', 'EmployeeName', 'Nombre del Empleado', 'Text', 1, 1, NULL, NULL, 0, @Now),
    (@EmpFieldEmployeeId, @EmpVersionId, 'employee_id', 'EmployeeId', 'Número de Identificación', 'Text', 1, 2, NULL, '^\d{6,12}$', 0, @Now),
    (@EmpFieldDepartment, @EmpVersionId, 'department', 'Department', 'Departamento', 'List', 1, 3, NULL, NULL, 0, @Now),
    (@EmpFieldPosition, @EmpVersionId, 'position', 'Position', 'Cargo', 'Text', 1, 4, NULL, NULL, 0, @Now),
    (@EmpFieldStartDate, @EmpVersionId, 'start_date', 'StartDate', 'Fecha de Ingreso', 'Date', 1, 5, NULL, NULL, 0, @Now),
    (@EmpFieldSalary, @EmpVersionId, 'salary', 'Salary', 'Salario Mensual', 'Number', 1, 6, NULL, NULL, 0, @Now),
    (@EmpFieldContractType, @EmpVersionId, 'contract_type', 'ContractType', 'Tipo de Contrato', 'List', 1, 7, NULL, NULL, 0, @Now),
    (@EmpFieldIsActive, @EmpVersionId, 'is_active', 'IsActive', 'Empleado Activo', 'Boolean', 1, 8, 'true', NULL, 0, @Now),
    (@EmpFieldNotes, @EmpVersionId, 'notes', 'Notes', 'Observaciones', 'Text', 0, 9, NULL, NULL, 0, @Now);

    INSERT INTO FieldOptions (Id, FieldDefinitionId, Value, DisplayOrder, IsActive, CreatedAtUtc) VALUES
    (NEWID(), @EmpFieldDepartment, 'Recursos Humanos', 1, 1, @Now),
    (NEWID(), @EmpFieldDepartment, 'Tecnología', 2, 1, @Now),
    (NEWID(), @EmpFieldDepartment, 'Finanzas', 3, 1, @Now),
    (NEWID(), @EmpFieldDepartment, 'Operaciones', 4, 1, @Now),
    (NEWID(), @EmpFieldDepartment, 'Comercial', 5, 1, @Now),
    (NEWID(), @EmpFieldDepartment, 'Legal', 6, 1, @Now);

    INSERT INTO FieldOptions (Id, FieldDefinitionId, Value, DisplayOrder, IsActive, CreatedAtUtc) VALUES
    (NEWID(), @EmpFieldContractType, 'Término Indefinido', 1, 1, @Now),
    (NEWID(), @EmpFieldContractType, 'Término Fijo', 2, 1, @Now),
    (NEWID(), @EmpFieldContractType, 'Prestación de Servicios', 3, 1, @Now),
    (NEWID(), @EmpFieldContractType, 'Obra o Labor', 4, 1, @Now);

    PRINT '    EMP seeded.';
END
ELSE
    PRINT '    EMP already exists, skipping.';

IF NOT EXISTS (SELECT 1 FROM RecordTypes WHERE Id = @VenTypeId)
BEGIN
    PRINT '    Seeding VEN record type...';

    INSERT INTO RecordTypes (Id, Name, Prefix, Description, IsActive, CurrentVersionId, CreatedAtUtc)
    VALUES (@VenTypeId, 'Venta de Inmueble', 'VEN',
            'Expediente de venta de inmueble con datos del comprador, vendedor, precio y forma de pago.',
            1, @VenVersionId, @Now);

    INSERT INTO RecordCounters (RecordTypeId, LastNumber)
    VALUES (@VenTypeId, 0);

    INSERT INTO RecordTypeVersions (Id, RecordTypeId, VersionNumber, IsActive, Status, CreatedAtUtc, PublishedAtUtc)
    VALUES (@VenVersionId, @VenTypeId, 1, 1, 'Published', @Now, @Now);

    INSERT INTO FieldDefinitions (Id, RecordTypeVersionId, FieldKey, Name, Label, DataType, IsRequired, DisplayOrder, DefaultValue, ValidationPattern, IsDeleted, CreatedAtUtc) VALUES
    (@VenFieldPropertyAddress, @VenVersionId, 'property_address', 'PropertyAddress', 'Dirección del Inmueble', 'Text', 1, 1, NULL, NULL, 0, @Now),
    (@VenFieldPropertyType, @VenVersionId, 'property_type', 'PropertyType', 'Tipo de Inmueble', 'List', 1, 2, NULL, NULL, 0, @Now),
    (@VenFieldSalePrice, @VenVersionId, 'sale_price', 'SalePrice', 'Precio de Venta', 'Number', 1, 3, NULL, NULL, 0, @Now),
    (@VenFieldArea, @VenVersionId, 'area_m2', 'AreaM2', 'Área (m²)', 'Number', 1, 4, NULL, NULL, 0, @Now),
    (@VenFieldSaleDate, @VenVersionId, 'sale_date', 'SaleDate', 'Fecha de Venta', 'Date', 1, 5, NULL, NULL, 0, @Now),
    (@VenFieldBuyerName, @VenVersionId, 'buyer_name', 'BuyerName', 'Nombre del Comprador', 'Text', 1, 6, NULL, NULL, 0, @Now),
    (@VenFieldSellerName, @VenVersionId, 'seller_name', 'SellerName', 'Nombre del Vendedor', 'Text', 1, 7, NULL, NULL, 0, @Now),
    (@VenFieldPaymentMethod, @VenVersionId, 'payment_method', 'PaymentMethod', 'Forma de Pago', 'List', 1, 8, NULL, NULL, 0, @Now),
    (@VenFieldHasParking, @VenVersionId, 'has_parking', 'HasParking', 'Incluye Parqueadero', 'Boolean', 0, 9, 'false', NULL, 0, @Now),
    (@VenFieldNotes, @VenVersionId, 'notes', 'Notes', 'Observaciones', 'Text', 0, 10, NULL, NULL, 0, @Now);

    INSERT INTO FieldOptions (Id, FieldDefinitionId, Value, DisplayOrder, IsActive, CreatedAtUtc) VALUES
    (NEWID(), @VenFieldPropertyType, 'Apartamento', 1, 1, @Now),
    (NEWID(), @VenFieldPropertyType, 'Casa', 2, 1, @Now),
    (NEWID(), @VenFieldPropertyType, 'Oficina', 3, 1, @Now),
    (NEWID(), @VenFieldPropertyType, 'Local Comercial', 4, 1, @Now),
    (NEWID(), @VenFieldPropertyType, 'Lote', 5, 1, @Now),
    (NEWID(), @VenFieldPropertyType, 'Bodega', 6, 1, @Now);

    INSERT INTO FieldOptions (Id, FieldDefinitionId, Value, DisplayOrder, IsActive, CreatedAtUtc) VALUES
    (NEWID(), @VenFieldPaymentMethod, 'Contado', 1, 1, @Now),
    (NEWID(), @VenFieldPaymentMethod, 'Crédito Hipotecario', 2, 1, @Now),
    (NEWID(), @VenFieldPaymentMethod, 'Leasing', 3, 1, @Now),
    (NEWID(), @VenFieldPaymentMethod, 'Cesantías', 4, 1, @Now);

    PRINT '    VEN seeded.';
END
ELSE
    PRINT '    VEN already exists, skipping.';

PRINT '=== DocuCore: Database initialization complete ===';
GO
