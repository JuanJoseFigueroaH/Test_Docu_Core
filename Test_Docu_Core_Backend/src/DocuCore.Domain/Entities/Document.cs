using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;

namespace DocuCore.Domain.Entities;

public sealed class Document : BaseEntity
{
    public Guid RecordId { get; private set; }
    public string FileName { get; private set; } = default!;
    public string ContentType { get; private set; } = default!;
    public long FileSizeBytes { get; private set; }
    public string StorageKey { get; private set; } = default!;
    public string? Sha256Hash { get; private set; }
    public DocumentStatus Status { get; private set; } = DocumentStatus.Pending;
    public StorageStatus StorageStatus { get; private set; } = StorageStatus.Uploading;
    public string? Description { get; private set; }

    private Document() { }

    public static Document Create(
        Guid recordId,
        string fileName,
        string contentType,
        long fileSizeBytes,
        string storageKey,
        string sha256Hash,
        string? description = null)
    {
        if (string.IsNullOrWhiteSpace(fileName))
            throw new BusinessRuleViolationException("File name is required.");
        if (fileSizeBytes <= 0)
            throw new BusinessRuleViolationException("File size must be positive.");
        if (string.IsNullOrWhiteSpace(storageKey))
            throw new BusinessRuleViolationException("Storage key is required.");
        if (string.IsNullOrWhiteSpace(sha256Hash))
            throw new BusinessRuleViolationException("SHA-256 hash is required.");

        return new Document
        {
            RecordId = recordId,
            FileName = fileName.Trim(),
            ContentType = contentType,
            FileSizeBytes = fileSizeBytes,
            StorageKey = storageKey,
            Sha256Hash = sha256Hash,
            Description = description?.Trim(),
            StorageStatus = StorageStatus.Uploading
        };
    }

    public void MarkAvailable(string permanentStorageKey)
    {
        if (StorageStatus != StorageStatus.Uploading)
            throw new BusinessRuleViolationException("Only uploading documents can be marked available.");
        if (string.IsNullOrWhiteSpace(permanentStorageKey))
            throw new BusinessRuleViolationException("Permanent storage key is required.");
        StorageKey = permanentStorageKey;
        StorageStatus = StorageStatus.Available;
        MarkUpdated();
    }

    public void MarkFailed()
    {
        StorageStatus = StorageStatus.Failed;
        MarkUpdated();
    }

    public void Approve()
    {
        if (Status != DocumentStatus.Pending)
            throw new BusinessRuleViolationException("Only pending documents can be approved.");
        Status = DocumentStatus.Approved;
        MarkUpdated();
    }

    public void Reject()
    {
        if (Status != DocumentStatus.Pending)
            throw new BusinessRuleViolationException("Only pending documents can be rejected.");
        Status = DocumentStatus.Rejected;
        MarkUpdated();
    }

    public bool IsDownloadable => StorageStatus == StorageStatus.Available;
}
