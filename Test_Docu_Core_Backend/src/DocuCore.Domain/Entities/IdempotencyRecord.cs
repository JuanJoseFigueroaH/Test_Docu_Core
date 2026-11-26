namespace DocuCore.Domain.Entities;

public sealed class IdempotencyRecord
{
    public string Key { get; private set; } = default!;
    public Guid RecordId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    private IdempotencyRecord() { }

    public static IdempotencyRecord Create(string key, Guid recordId)
    {
        return new IdempotencyRecord
        {
            Key = key,
            RecordId = recordId,
            CreatedAtUtc = DateTime.UtcNow
        };
    }
}
