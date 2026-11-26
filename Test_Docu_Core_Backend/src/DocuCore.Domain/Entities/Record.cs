using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using DocuCore.Domain.ValueObjects;

namespace DocuCore.Domain.Entities;

public sealed class Record : BaseEntity
{
    public Guid RecordTypeVersionId { get; private set; }
    public string Code { get; private set; } = default!;
    public int SequenceNumber { get; private set; }
    public string Title { get; private set; } = default!;
    public RecordStatus Status { get; private set; } = RecordStatus.Draft;
    public byte[] RowVersion { get; private set; } = default!;

    private readonly List<RecordFieldValue> _fieldValues = [];
    public IReadOnlyCollection<RecordFieldValue> FieldValues => _fieldValues.AsReadOnly();

    private readonly List<Document> _documents = [];
    public IReadOnlyCollection<Document> Documents => _documents.AsReadOnly();

    private Record() { }

    public static Record Create(
        Guid recordTypeVersionId,
        ConsecutiveCode consecutiveCode,
        string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new BusinessRuleViolationException("Record title is required.");

        return new Record
        {
            RecordTypeVersionId = recordTypeVersionId,
            Code = consecutiveCode.Value,
            SequenceNumber = consecutiveCode.Number,
            Title = title.Trim()
        };
    }

    public static Record CreatePending(Guid recordTypeVersionId, string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new BusinessRuleViolationException("Record title is required.");

        return new Record
        {
            RecordTypeVersionId = recordTypeVersionId,
            Code = "PENDING",
            SequenceNumber = 0,
            Title = title.Trim()
        };
    }

    public void SetConsecutive(string code, int sequenceNumber)
    {
        if (string.IsNullOrWhiteSpace(code))
            throw new BusinessRuleViolationException("Record code is required.");
        if (sequenceNumber <= 0)
            throw new BusinessRuleViolationException("Sequence number must be positive.");

        Code = code;
        SequenceNumber = sequenceNumber;
    }

    public void SetFieldValues(List<RecordFieldValue> fieldValues)
    {
        _fieldValues.Clear();
        _fieldValues.AddRange(fieldValues);
        MarkUpdated();
    }

    public void AddDocument(Document document)
    {
        _documents.Add(document);
        MarkUpdated();
    }

    public void Activate()
    {
        if (Status != RecordStatus.Draft)
            throw new BusinessRuleViolationException("Only draft records can be activated.");
        Status = RecordStatus.Active;
        MarkUpdated();
    }

    public void Close()
    {
        if (Status != RecordStatus.Active)
            throw new BusinessRuleViolationException("Only active records can be closed.");
        Status = RecordStatus.Closed;
        MarkUpdated();
    }

    public void Archive()
    {
        if (Status != RecordStatus.Closed)
            throw new BusinessRuleViolationException("Only closed records can be archived.");
        Status = RecordStatus.Archived;
        MarkUpdated();
    }

    public void UpdateTitle(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new BusinessRuleViolationException("Record title is required.");
        Title = title.Trim();
        MarkUpdated();
    }
}
