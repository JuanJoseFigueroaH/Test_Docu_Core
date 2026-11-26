using System.Data;
using DocuCore.Application.Ports.Outbound;
using DocuCore.Domain.Entities;
using DocuCore.Infrastructure.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace DocuCore.Infrastructure.Services;

public sealed class TransactionalRecordCreator(DocuCoreDbContext context) : ITransactionalRecordCreator
{
    public async Task<(int SequenceNumber, string Code)> CreateRecordAtomicallyAsync(
        Record record,
        List<RecordFieldValue> fieldValues,
        Guid recordTypeId,
        string prefix,
        string? idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var strategy = context.Database.CreateExecutionStrategy();

        return await strategy.ExecuteAsync(async ct =>
        {
            var connection = context.Database.GetDbConnection();
            if (connection.State != ConnectionState.Open)
                await connection.OpenAsync(ct);

            await using var transaction = await connection.BeginTransactionAsync(
                IsolationLevel.ReadCommitted, ct);

            await context.Database.UseTransactionAsync(transaction, ct);

            try
            {
                var recordTypeIdParam = new SqlParameter("@RecordTypeId", SqlDbType.UniqueIdentifier) { Value = recordTypeId };
                var nextNumberParam = new SqlParameter("@NextNumber", SqlDbType.Int) { Direction = ParameterDirection.Output };

                await context.Database.ExecuteSqlRawAsync(
                    "EXEC [dbo].[usp_AllocateRecordSequence] @RecordTypeId, @NextNumber OUTPUT",
                    [recordTypeIdParam, nextNumberParam],
                    ct);

                int sequenceNumber = (int)nextNumberParam.Value;
                string code = $"{prefix}-{sequenceNumber:D6}";

                record.SetConsecutive(code, sequenceNumber);

                record.SetFieldValues(fieldValues);

                await context.Records.AddAsync(record, ct);

                if (!string.IsNullOrWhiteSpace(idempotencyKey))
                {
                    var idempotencyRecord = IdempotencyRecord.Create(idempotencyKey, record.Id);
                    await context.IdempotencyRecords.AddAsync(idempotencyRecord, ct);
                }

                await context.SaveChangesAsync(ct);

                await transaction.CommitAsync(ct);

                await context.Database.UseTransactionAsync(null, ct);

                return (sequenceNumber, code);
            }
            catch
            {
                await transaction.RollbackAsync(ct);

                await context.Database.UseTransactionAsync(null, ct);
                context.ChangeTracker.Clear();
                throw;
            }
        }, cancellationToken);
    }

    public async Task<Guid?> GetExistingRecordIdForIdempotencyKeyAsync(
        string idempotencyKey,
        CancellationToken cancellationToken = default)
    {
        var existing = await context.IdempotencyRecords
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Key == idempotencyKey, cancellationToken);

        return existing?.RecordId;
    }
}
