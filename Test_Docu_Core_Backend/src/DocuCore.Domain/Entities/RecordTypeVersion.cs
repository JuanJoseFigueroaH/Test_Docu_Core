using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.Rules;

namespace DocuCore.Domain.Entities;

public sealed class RecordTypeVersion : BaseEntity
{
    public Guid RecordTypeId { get; private set; }
    public int VersionNumber { get; private set; }
    public bool IsActive { get; private set; } = true;
    public VersionStatus Status { get; private set; } = VersionStatus.Draft;
    public DateTime? PublishedAtUtc { get; private set; }
    public string? ChangeDescription { get; private set; }

    private readonly List<FieldDefinition> _fieldDefinitions = [];
    public IReadOnlyCollection<FieldDefinition> FieldDefinitions => _fieldDefinitions.AsReadOnly();

    private RecordTypeVersion() { }

    internal static RecordTypeVersion Create(Guid recordTypeId, int versionNumber, List<FieldDefinition> fields)
    {
        if (recordTypeId == Guid.Empty)
            throw new BusinessRuleViolationException("Record type ID is required.");
        if (versionNumber <= 0)
            throw new BusinessRuleViolationException("Version number must be positive.");
        if (fields.Count > DomainConstants.MaxFieldsPerVersion)
            throw new BusinessRuleViolationException($"A version cannot have more than {DomainConstants.MaxFieldsPerVersion} fields.");

        var duplicateKeys = fields.GroupBy(f => f.FieldKey, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();
        if (duplicateKeys.Count > 0)
            throw new BusinessRuleViolationException($"Duplicate field keys: {string.Join(", ", duplicateKeys)}.");

        var duplicateNames = fields.GroupBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
            .Where(g => g.Count() > 1)
            .Select(g => g.Key)
            .ToList();
        if (duplicateNames.Count > 0)
            throw new BusinessRuleViolationException($"Duplicate field names: {string.Join(", ", duplicateNames)}.");

        foreach (var field in fields)
        {
            if (field.DataType == FieldType.List && field.Options.Count == 0)
                throw new BusinessRuleViolationException($"List field '{field.FieldKey}' must have at least one option.");
            if (field.DataType != FieldType.List && field.Options.Count > 0)
                throw new BusinessRuleViolationException($"Non-list field '{field.FieldKey}' cannot have options.");
        }

        var version = new RecordTypeVersion
        {
            RecordTypeId = recordTypeId,
            VersionNumber = versionNumber,
            Status = VersionStatus.Draft
        };

        foreach (var field in fields)
        {
            version._fieldDefinitions.Add(field);
        }

        return version;
    }

    internal static RecordTypeVersion CreatePublished(Guid recordTypeId, int versionNumber, List<FieldDefinition> fields)
    {
        var version = Create(recordTypeId, versionNumber, fields);
        version.Status = VersionStatus.Published;
        version.PublishedAtUtc = DateTime.UtcNow;
        version.IsActive = true;
        return version;
    }

    public void Publish()
    {
        if (Status != VersionStatus.Draft)
            throw new BusinessRuleViolationException($"Only draft versions can be published. Current status: {Status}.");

        Status = VersionStatus.Published;
        PublishedAtUtc = DateTime.UtcNow;
        IsActive = true;
        MarkUpdated();
    }

    public void Supersede()
    {
        if (Status != VersionStatus.Published)
            throw new BusinessRuleViolationException("Only published versions can be superseded.");

        Status = VersionStatus.Superseded;
        IsActive = false;
        MarkUpdated();
    }

    public void Deactivate()
    {
        IsActive = false;
        MarkUpdated();
    }

    public void SetChangeDescription(string? description)
    {
        ChangeDescription = description?.Trim();
    }
}
