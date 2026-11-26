using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.Rules;

namespace DocuCore.Domain.Entities;

public sealed class FieldDefinition : BaseEntity
{
    public Guid RecordTypeVersionId { get; private set; }
    public string FieldKey { get; private set; } = default!;
    public string Name { get; private set; } = default!;
    public string Label { get; private set; } = default!;
    public FieldType DataType { get; private set; }
    public bool IsRequired { get; private set; }
    public int DisplayOrder { get; private set; }
    public string? DefaultValue { get; private set; }
    public string? ValidationPattern { get; private set; }
    public bool IsDeleted { get; private set; }

    private readonly List<FieldOption> _options = [];
    public IReadOnlyCollection<FieldOption> Options => _options.AsReadOnly();

    private FieldDefinition() { }

    public static FieldDefinition Create(
        Guid versionId,
        string fieldKey,
        string name,
        string label,
        FieldType dataType,
        bool isRequired,
        int displayOrder,
        string? defaultValue = null,
        string? validationPattern = null)
    {
        if (string.IsNullOrWhiteSpace(fieldKey))
            throw new BusinessRuleViolationException("Field key is required.");
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleViolationException("Field name is required.");
        if (string.IsNullOrWhiteSpace(label))
            throw new BusinessRuleViolationException("Field label is required.");
        if (fieldKey.Length > DomainConstants.MaxFieldKeyLength)
            throw new BusinessRuleViolationException($"Field key cannot exceed {DomainConstants.MaxFieldKeyLength} characters.");
        if (name.Length > DomainConstants.MaxFieldNameLength)
            throw new BusinessRuleViolationException($"Field name cannot exceed {DomainConstants.MaxFieldNameLength} characters.");
        if (label.Length > DomainConstants.MaxFieldLabelLength)
            throw new BusinessRuleViolationException($"Field label cannot exceed {DomainConstants.MaxFieldLabelLength} characters.");
        if (displayOrder <= 0)
            throw new BusinessRuleViolationException("Display order must be positive.");

        return new FieldDefinition
        {
            RecordTypeVersionId = versionId,
            FieldKey = fieldKey.Trim(),
            Name = name.Trim(),
            Label = label.Trim(),
            DataType = dataType,
            IsRequired = isRequired,
            DisplayOrder = displayOrder,
            DefaultValue = defaultValue,
            ValidationPattern = validationPattern
        };
    }

    public FieldOption AddOption(string value, int displayOrder)
    {
        if (DataType != FieldType.List)
            throw new BusinessRuleViolationException($"Options can only be added to List fields. Field '{FieldKey}' is {DataType}.");

        if (_options.Count >= DomainConstants.MaxOptionsPerField)
            throw new BusinessRuleViolationException($"A field cannot have more than {DomainConstants.MaxOptionsPerField} options.");

        if (_options.Any(o => string.Equals(o.Value, value.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new BusinessRuleViolationException($"Duplicate option value '{value}' in field '{FieldKey}'.");

        var option = FieldOption.Create(Id, value, displayOrder);
        _options.Add(option);
        return option;
    }

    public void SoftDelete()
    {
        IsDeleted = true;
        MarkUpdated();
    }
}
