using DocuCore.Domain.Entities;

namespace DocuCore.Application.Ports.Outbound;

public interface ITransactionalRecordCreator
{
    Task<(int SequenceNumber, string Code)> CreateRecordAtomicallyAsync(
        Record record,
        List<RecordFieldValue> fieldValues,
        Guid recordTypeId,
        string prefix,
        string? idempotencyKey,
        CancellationToken cancellationToken = default);

    Task<Guid?> GetExistingRecordIdForIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default);
}
