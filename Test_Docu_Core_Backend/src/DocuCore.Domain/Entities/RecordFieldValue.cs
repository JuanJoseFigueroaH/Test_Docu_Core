namespace DocuCore.Domain.Entities;

public sealed class RecordFieldValue
{
    public Guid RecordId { get; private set; }
    public Guid FieldDefinitionId { get; private set; }
    public string? TextValue { get; private set; }
    public decimal? NumberValue { get; private set; }
    public DateTime? DateValue { get; private set; }
    public Guid? OptionId { get; private set; }

    private RecordFieldValue() { }

    public static RecordFieldValue CreateText(Guid recordId, Guid fieldDefinitionId, string? textValue)
    {
        return new RecordFieldValue
        {
            RecordId = recordId,
            FieldDefinitionId = fieldDefinitionId,
            TextValue = textValue
        };
    }

    public static RecordFieldValue CreateNumber(Guid recordId, Guid fieldDefinitionId, decimal? numberValue)
    {
        return new RecordFieldValue
        {
            RecordId = recordId,
            FieldDefinitionId = fieldDefinitionId,
            NumberValue = numberValue
        };
    }

    public static RecordFieldValue CreateDate(Guid recordId, Guid fieldDefinitionId, DateTime? dateValue)
    {
        return new RecordFieldValue
        {
            RecordId = recordId,
            FieldDefinitionId = fieldDefinitionId,
            DateValue = dateValue
        };
    }

    public static RecordFieldValue CreateBoolean(Guid recordId, Guid fieldDefinitionId, bool? boolValue)
    {
        return new RecordFieldValue
        {
            RecordId = recordId,
            FieldDefinitionId = fieldDefinitionId,
            TextValue = boolValue?.ToString()
        };
    }

    public static RecordFieldValue CreateList(Guid recordId, Guid fieldDefinitionId, Guid? optionId)
    {
        return new RecordFieldValue
        {
            RecordId = recordId,
            FieldDefinitionId = fieldDefinitionId,
            OptionId = optionId
        };
    }
}
