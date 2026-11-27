SET NOCOUNT ON;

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

INSERT INTO RecordTypes (Id, Name, Prefix, Description, IsActive, CurrentVersionId, CreatedAtUtc)
VALUES (@EmpTypeId, 'Historia Laboral de Empleado', 'EMP', 
        'Expediente de historia laboral con datos del empleado, cargo, salario y tipo de contrato.',
        1, @EmpVersionId, @Now);

INSERT INTO RecordCounters (RecordTypeId, LastNumber)
VALUES (@EmpTypeId, 0);

INSERT INTO RecordTypeVersions (Id, RecordTypeId, VersionNumber, IsActive, CreatedAtUtc)
VALUES (@EmpVersionId, @EmpTypeId, 1, 1, @Now);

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

INSERT INTO RecordTypes (Id, Name, Prefix, Description, IsActive, CurrentVersionId, CreatedAtUtc)
VALUES (@VenTypeId, 'Venta de Inmueble', 'VEN',
        'Expediente de venta de inmueble con datos del comprador, vendedor, precio y forma de pago.',
        1, @VenVersionId, @Now);

INSERT INTO RecordCounters (RecordTypeId, LastNumber)
VALUES (@VenTypeId, 0);

INSERT INTO RecordTypeVersions (Id, RecordTypeId, VersionNumber, IsActive, CreatedAtUtc)
VALUES (@VenVersionId, @VenTypeId, 1, 1, @Now);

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

PRINT 'Seed data created successfully.';
PRINT 'EMP RecordType ID: ' + CAST(@EmpTypeId AS NVARCHAR(50));
PRINT 'VEN RecordType ID: ' + CAST(@VenTypeId AS NVARCHAR(50));
GO
