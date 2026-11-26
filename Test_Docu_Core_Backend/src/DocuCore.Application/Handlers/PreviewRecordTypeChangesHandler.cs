using DocuCore.Application.DTOs;
using DocuCore.Application.Mappings;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Application.Queries;
using DocuCore.Application.Services;
using DocuCore.Domain.Entities;
using DocuCore.Domain.Enums;
using DocuCore.Domain.Exceptions;
using MediatR;

namespace DocuCore.Application.Handlers;

public sealed class PreviewRecordTypeChangesHandler(
    IRecordTypeRepository recordTypeRepository) : IRequestHandler<PreviewRecordTypeChangesQuery, VersionPreviewDto>
{
    public async Task<VersionPreviewDto> Handle(PreviewRecordTypeChangesQuery request, CancellationToken cancellationToken)
    {
        var recordType = await recordTypeRepository.GetByIdWithVersionsAsync(request.RecordTypeId, cancellationToken)
            ?? throw new EntityNotFoundException(nameof(RecordType), request.RecordTypeId);

        var draftVersion = recordType.GetDraftVersion()
            ?? throw new BusinessRuleViolationException("No draft version exists for this record type. Create a draft first.");

        var currentVersion = recordType.GetCurrentVersion();

        VersionComparisonDto comparison;
        if (currentVersion is not null)
        {
            comparison = VersionComparisonService.Compare(currentVersion, draftVersion);
        }
        else
        {
            var changes = draftVersion.FieldDefinitions
                .Where(f => !f.IsDeleted)
                .Select(f => new VersionChangeDto(
                    f.FieldKey,
                    VersionChangeType.FieldAdded.ToString(),
                    IsBreaking: false,
                    $"New field '{f.Label}' ({f.DataType}) added.",
                    FromValue: null,
                    ToValue: $"{f.DataType}, Required={f.IsRequired}"))
                .ToList();

            comparison = new VersionComparisonDto(
                0, draftVersion.VersionNumber, false, changes,
                new VersionImpactSummaryDto(0, 0, 0, "No existing records. Safe to publish."));
        }

        var recordCounts = await recordTypeRepository.CountRecordsByRecordTypeIdAsync(request.RecordTypeId, cancellationToken);

        int totalCurrentVersion = currentVersion is not null && recordCounts.TryGetValue(currentVersion.Id, out int cv) ? cv : 0;
        int totalAcrossAll = recordCounts.Values.Sum();
        int versionsWithRecords = recordCounts.Count(kv => kv.Value > 0);

        string recommendation = BuildRecommendation(comparison, totalCurrentVersion, totalAcrossAll);

        var impact = new VersionImpactSummaryDto(
            totalCurrentVersion,
            totalAcrossAll,
            versionsWithRecords,
            recommendation);

        comparison = comparison with { Impact = impact };

        var affectedVersions = recordType.Versions
            .Where(v => v.Status == VersionStatus.Published || v.Status == VersionStatus.Superseded)
            .OrderByDescending(v => v.VersionNumber)
            .Select(v =>
            {
                recordCounts.TryGetValue(v.Id, out int count);
                return new VersionHistoryDto(
                    v.Id,
                    v.VersionNumber,
                    v.Status.ToString(),
                    v.CreatedAtUtc,
                    v.PublishedAtUtc,
                    v.ChangeDescription,
                    count,
                    v.FieldDefinitions.OrderBy(f => f.DisplayOrder).Select(RecordTypeMapper.ToFieldDto).ToList());
            })
            .ToList();

        return new VersionPreviewDto(comparison, impact, affectedVersions);
    }

    private static string BuildRecommendation(VersionComparisonDto comparison, int currentVersionRecords, int totalRecords)
    {
        if (totalRecords == 0)
            return "No existing records. Safe to publish.";

        if (!comparison.HasBreakingChanges)
            return $"All changes are compatible. {totalRecords} existing record(s) will not be affected.";

        var breakingChanges = comparison.Changes.Where(c => c.IsBreaking).ToList();
        return $"WARNING: {breakingChanges.Count} breaking change(s) detected. " +
               $"{currentVersionRecords} record(s) on current version, {totalRecords} total. " +
               "Existing records will retain their original version and data. " +
               "New records will use the new field configuration.";
    }
}
