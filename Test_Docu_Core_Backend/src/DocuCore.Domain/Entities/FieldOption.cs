using DocuCore.Domain.Exceptions;

namespace DocuCore.Domain.Entities;

public sealed class FieldOption : BaseEntity
{
    public Guid FieldDefinitionId { get; private set; }
    public string Value { get; private set; } = default!;
    public int DisplayOrder { get; private set; }
    public bool IsActive { get; private set; } = true;

    private FieldOption() { }

    internal static FieldOption Create(Guid fieldDefinitionId, string value, int displayOrder)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new BusinessRuleViolationException("Option value is required.");

        return new FieldOption
        {
            FieldDefinitionId = fieldDefinitionId,
            Value = value.Trim(),
            DisplayOrder = displayOrder
        };
    }

    public void Deactivate()
    {
        IsActive = false;
        MarkUpdated();
    }
}
