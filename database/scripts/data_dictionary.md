# DocuCore - Data Dictionary

## Strategy: Typed EAV with Immutable Versioning

### Why Typed EAV?

| Strategy | Pros | Cons | Decision |
|---|---|---|---|
| **JSON columns** | Flexible, simple queries | No type safety, poor indexing, schema drift | Rejected |
| **Traditional EAV** | Flexible | All values as strings, no type constraints, slow aggregations | Rejected |
| **Typed EAV** | Type safety, indexable typed columns, flexible schema | More JOINs, slightly complex queries | **Selected** |
| **Dynamic tables per type** | Best query performance | Schema management nightmare, DDL at runtime | Rejected |

**Typed EAV** stores values in dedicated typed columns (TextValue, NumberValue, DateValue, OptionId) enabling SQL Server to use proper indexes and type comparisons without runtime casting.

## Tables

### RecordTypes
| Column | Type | Nullable | Constraint | Description |
|---|---|---|---|---|
| Id | uniqueidentifier | No | PK | Unique identifier |
| Name | nvarchar(200) | No | | Display name |
| Prefix | nvarchar(10) | No | UX (unique) | Immutable prefix for consecutive codes |
| Description | nvarchar(1000) | Yes | | Optional description |
| IsActive | bit | No | Default: true | Soft delete flag |
| CurrentVersionId | uniqueidentifier | Yes | | Points to active version |
| RowVersion | rowversion | No | Concurrency token | Optimistic concurrency |
| CreatedAtUtc | datetime2 | No | | UTC creation timestamp |
| UpdatedAtUtc | datetime2 | Yes | | UTC last update timestamp |

### RecordTypeVersions
| Column | Type | Nullable | Constraint | Description |
|---|---|---|---|---|
| Id | uniqueidentifier | No | PK | Unique identifier |
| RecordTypeId | uniqueidentifier | No | FK -> RecordTypes | Parent record type |
| VersionNumber | int | No | UX (RecordTypeId, VersionNumber) | Sequential version |
| IsActive | bit | No | Default: true | Active version flag |
| CreatedAtUtc | datetime2 | No | | UTC creation timestamp |
| UpdatedAtUtc | datetime2 | Yes | | UTC last update timestamp |

### FieldDefinitions
| Column | Type | Nullable | Constraint | Description |
|---|---|---|---|---|
| Id | uniqueidentifier | No | PK | Unique identifier |
| RecordTypeVersionId | uniqueidentifier | No | FK -> RecordTypeVersions | Parent version |
| FieldKey | nvarchar(100) | No | UX (VersionId, FieldKey) | Stable logical identifier across versions |
| Name | nvarchar(100) | No | UX (VersionId, Name) | Internal name |
| Label | nvarchar(200) | No | | Display label |
| DataType | nvarchar(20) | No | | Text, Number, Date, Boolean, List |
| IsRequired | bit | No | | Mandatory field flag |
| DisplayOrder | int | No | | UI ordering |
| DefaultValue | nvarchar(500) | Yes | | Default value |
| ValidationPattern | nvarchar(500) | Yes | | Regex pattern |
| IsDeleted | bit | No | Default: false | Soft delete for field evolution |
| CreatedAtUtc | datetime2 | No | | UTC creation timestamp |

### FieldOptions
| Column | Type | Nullable | Constraint | Description |
|---|---|---|---|---|
| Id | uniqueidentifier | No | PK | Unique identifier |
| FieldDefinitionId | uniqueidentifier | No | FK -> FieldDefinitions | Parent list field |
| Value | nvarchar(500) | No | UX (FieldDefinitionId, Value) | Option display value |
| DisplayOrder | int | No | | UI ordering |
| IsActive | bit | No | Default: true | Soft delete flag |
| CreatedAtUtc | datetime2 | No | | UTC creation timestamp |

### RecordCounters
| Column | Type | Nullable | Constraint | Description |
|---|---|---|---|---|
| RecordTypeId | uniqueidentifier | No | PK, FK -> RecordTypes | 1:1 with RecordType |
| LastNumber | int | No | Default: 0 | Last assigned sequence number |
| RowVersion | rowversion | No | Concurrency token | Optimistic concurrency |

### Records
| Column | Type | Nullable | Constraint | Description |
|---|---|---|---|---|
| Id | uniqueidentifier | No | PK | Unique identifier |
| RecordTypeVersionId | uniqueidentifier | No | FK -> RecordTypeVersions | Version used at creation |
| Code | nvarchar(50) | No | UX (unique) | Consecutive code (PREFIX-000001) |
| SequenceNumber | int | No | CK > 0 | Sequential number within type |
| Title | nvarchar(500) | No | | Record title |
| Status | nvarchar(20) | No | | Draft, Active, Closed, Archived |
| RowVersion | rowversion | No | Concurrency token | Optimistic concurrency |
| CreatedAtUtc | datetime2 | No | | UTC creation timestamp |
| UpdatedAtUtc | datetime2 | Yes | | UTC last update timestamp |

### RecordFieldValues
| Column | Type | Nullable | Constraint | Description |
|---|---|---|---|---|
| RecordId | uniqueidentifier | No | CPK, FK -> Records | Parent record |
| FieldDefinitionId | uniqueidentifier | No | CPK, FK -> FieldDefinitions | Field definition |
| TextValue | nvarchar(4000) | Yes | Filtered index | Text/Boolean value |
| NumberValue | decimal(18,6) | Yes | Filtered index | Numeric value |
| DateValue | date | Yes | Filtered index | Date value |
| OptionId | uniqueidentifier | Yes | FK -> FieldOptions, Filtered index | List selection |

### Documents
| Column | Type | Nullable | Constraint | Description |
|---|---|---|---|---|
| Id | uniqueidentifier | No | PK | Unique identifier |
| RecordId | uniqueidentifier | No | FK -> Records | Parent record |
| FileName | nvarchar(255) | No | | Original file name |
| ContentType | nvarchar(100) | No | | MIME type |
| FileSizeBytes | bigint | No | | File size in bytes |
| StorageKey | nvarchar(1000) | No | | Storage backend path/key |
| Sha256Hash | nchar(64) | Yes | Filtered index | Integrity hash |
| Status | nvarchar(20) | No | | Pending, Approved, Rejected |
| Description | nvarchar(500) | Yes | | Optional description |
| CreatedAtUtc | datetime2 | No | | UTC creation timestamp |

## NumberValue Precision

`decimal(18,6)` provides:
- 18 total digits, 6 decimal places
- Range: -999,999,999,999.999999 to 999,999,999,999.999999
- Suitable for monetary values (salaries, prices) and measurements (area m²)

## FieldKey Concept

`FieldKey` is a stable logical identifier that persists across versions. When a RecordType evolves from v1 to v2, fields with the same `FieldKey` represent the same logical concept (e.g., `salary` in both versions), enabling:
- Historical field value tracking across versions
- Dynamic search across all versions of a field
- Field evolution (type changes, requirement changes)
