using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class GetRecordDocumentsHandler(
    IRecordRepository recordRepository,
    IDocumentRepository documentRepository) : IRequestHandler<GetRecordDocumentsQuery, List<DocumentDto>>
{
    public async Task<List<DocumentDto>> Handle(GetRecordDocumentsQuery request, CancellationToken cancellationToken)
    {
        var record = await recordRepository.GetByIdAsync(request.RecordId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(Record), request.RecordId);

        var documents = await documentRepository.GetByRecordIdAsync(record.Id, cancellationToken);

        return documents
            .Where(d => d.StorageStatus == StorageStatus.Available)
            .Select(DocumentMapper.ToDto)
            .ToList();
    }
}
