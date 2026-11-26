namespace DocuCore.Domain.Enums;

public enum VersionChangeType
{
    FieldAdded = 1,

    FieldRemoved = 2,

    FieldTypeChanged = 3,

    FieldMadeRequired = 4,

    FieldMadeOptional = 5,

    FieldMetadataChanged = 6,

    OptionAdded = 7,

    OptionRemoved = 8,

    DefaultValueChanged = 9,

    ValidationPatternChanged = 10
}
