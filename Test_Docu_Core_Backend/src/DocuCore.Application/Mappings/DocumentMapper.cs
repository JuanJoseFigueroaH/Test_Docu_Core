using DocuCore.Application.DTOs;
using DocuCore.Domain.Entities;

namespace DocuCore.Application.Mappings;

public static class DocumentMapper
{
    public static DocumentDto ToDto(Document entity)
    {
        return new DocumentDto(
            entity.Id,
            entity.RecordId,
            entity.FileName,
            entity.ContentType,
            entity.FileSizeBytes,
            entity.Sha256Hash,
            entity.Status.ToString(),
            entity.StorageStatus.ToString(),
            entity.Description,
            entity.CreatedAtUtc);
    }
}
