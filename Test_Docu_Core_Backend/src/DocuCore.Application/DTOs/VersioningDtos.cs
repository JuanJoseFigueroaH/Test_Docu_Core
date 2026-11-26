using DocuCore.Application.Commands;

namespace DocuCore.Application.DTOs;

public sealed record CreateRecordTypeVersionRequest(
    List<CreateFieldDefinitionDto> Fields,
    string? ChangeDescription);

public sealed record VersionHistoryDto(
    Guid Id,
    int VersionNumber,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? PublishedAtUtc,
    string? ChangeDescription,
    int RecordCount,
    List<FieldDefinitionDto> FieldDefinitions);

public sealed record VersionComparisonDto(
    int FromVersion,
    int ToVersion,
    bool HasBreakingChanges,
    List<VersionChangeDto> Changes,
    VersionImpactSummaryDto Impact);

public sealed record VersionChangeDto(
    string FieldKey,
    string ChangeType,
    bool IsBreaking,
    string Description,
    string? FromValue,
    string? ToValue);

public sealed record VersionImpactSummaryDto(
    int TotalRecordsOnCurrentVersion,
    int TotalRecordsAcrossAllVersions,
    int VersionsWithRecords,
    string Recommendation);

public sealed record VersionPreviewDto(
    VersionComparisonDto Comparison,
    VersionImpactSummaryDto Impact,
    List<VersionHistoryDto> AffectedVersions);

public sealed record PublishVersionResultDto(
    Guid RecordTypeId,
    int PublishedVersionNumber,
    int? SupersededVersionNumber,
    DateTime PublishedAtUtc,
    RecordTypeVersionDto Version);
