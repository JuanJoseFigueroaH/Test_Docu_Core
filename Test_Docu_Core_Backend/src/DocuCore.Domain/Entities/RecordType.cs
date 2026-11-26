using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;

namespace DocuCore.Domain.Entities;

public sealed class RecordType : BaseEntity
{
    public string Name { get; private set; } = default!;
    public string Prefix { get; private set; } = default!;
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public Guid? CurrentVersionId { get; private set; }
    public byte[] RowVersion { get; private set; } = default!;

    private readonly List<RecordTypeVersion> _versions = [];
    public IReadOnlyCollection<RecordTypeVersion> Versions => _versions.AsReadOnly();

    public RecordCounter? Counter { get; private set; }

    private RecordType() { }

    public static RecordType Create(string name, string prefix, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleViolationException("Record type name is required.");
        if (string.IsNullOrWhiteSpace(prefix))
            throw new BusinessRuleViolationException("Record type prefix is required.");

        var recordType = new RecordType
        {
            Name = name.Trim(),
            Prefix = prefix.Trim().ToUpperInvariant(),
            Description = description?.Trim()
        };

        return recordType;
    }

    public RecordTypeVersion AddVersion(int versionNumber, List<FieldDefinition> fields)
    {
        if (!IsActive)
            throw new BusinessRuleViolationException("Cannot add versions to inactive record types.");
        if (_versions.Any(v => v.VersionNumber == versionNumber))
            throw new BusinessRuleViolationException($"Version {versionNumber} already exists.");

        var version = RecordTypeVersion.CreatePublished(Id, versionNumber, fields);
        _versions.Add(version);

        if (CurrentVersionId.HasValue)
        {
            var previous = _versions.FirstOrDefault(v => v.Id == CurrentVersionId.Value);
            if (previous is not null && previous.Status == VersionStatus.Published)
                previous.Supersede();
            else
                previous?.Deactivate();
        }

        CurrentVersionId = version.Id;
        MarkUpdated();
        return version;
    }

    public RecordTypeVersion AddDraftVersion(int versionNumber, List<FieldDefinition> fields, string? changeDescription = null)
    {
        if (!IsActive)
            throw new BusinessRuleViolationException("Cannot add versions to inactive record types.");
        if (_versions.Any(v => v.VersionNumber == versionNumber))
            throw new BusinessRuleViolationException($"Version {versionNumber} already exists.");
        if (_versions.Any(v => v.Status == VersionStatus.Draft))
            throw new BusinessRuleViolationException("A draft version already exists. Publish or discard it before creating a new one.");

        var version = RecordTypeVersion.Create(Id, versionNumber, fields);
        version.SetChangeDescription(changeDescription);
        _versions.Add(version);
        MarkUpdated();
        return version;
    }

    public RecordTypeVersion PublishVersion(int versionNumber)
    {
        if (!IsActive)
            throw new BusinessRuleViolationException("Cannot publish versions on inactive record types.");

        var draft = _versions.FirstOrDefault(v => v.VersionNumber == versionNumber)
            ?? throw new BusinessRuleViolationException($"Version {versionNumber} not found.");

        if (draft.Status != VersionStatus.Draft)
            throw new BusinessRuleViolationException($"Version {versionNumber} is not in Draft status. Current status: {draft.Status}.");

        if (CurrentVersionId.HasValue)
        {
            var current = _versions.FirstOrDefault(v => v.Id == CurrentVersionId.Value);
            if (current is not null && current.Status == VersionStatus.Published)
                current.Supersede();
        }

        draft.Publish();
        CurrentVersionId = draft.Id;
        MarkUpdated();
        return draft;
    }

    public RecordTypeVersion? GetDraftVersion() =>
        _versions.FirstOrDefault(v => v.Status == VersionStatus.Draft);

    public RecordTypeVersion? GetVersionByNumber(int versionNumber) =>
        _versions.FirstOrDefault(v => v.VersionNumber == versionNumber);

    public void InitializeCounter()
    {
        if (Counter is not null)
            throw new BusinessRuleViolationException("Counter already initialized.");
        Counter = RecordCounter.Create(Id);
    }

    public int GetNextVersionNumber() =>
        _versions.Count == 0 ? 1 : _versions.Max(v => v.VersionNumber) + 1;

    public RecordTypeVersion? GetCurrentVersion() =>
        _versions.FirstOrDefault(v => v.Id == CurrentVersionId);

    public void Deactivate()
    {
        IsActive = false;
        MarkUpdated();
    }

    public void Update(string name, string? description)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new BusinessRuleViolationException("Record type name is required.");
        Name = name.Trim();
        Description = description?.Trim();
        MarkUpdated();
    }

    public bool HasEmittedRecords() => Counter is not null && Counter.LastNumber > 0;
}
