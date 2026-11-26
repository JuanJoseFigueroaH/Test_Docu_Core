using DocuCore.Application.DTOs;
using MediatR;

namespace DocuCore.Application.Queries;

public sealed record PreviewRecordTypeChangesQuery(
    Guid RecordTypeId) : IRequest<VersionPreviewDto>;
