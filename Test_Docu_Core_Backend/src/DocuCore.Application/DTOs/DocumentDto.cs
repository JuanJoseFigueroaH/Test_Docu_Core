namespace DocuCore.Application.DTOs;

public sealed record DocumentDto(
    Guid Id,
    Guid RecordId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string? Sha256Hash,
    string Status,
    string StorageStatus,
    string? Description,
    DateTime CreatedAtUtc);
