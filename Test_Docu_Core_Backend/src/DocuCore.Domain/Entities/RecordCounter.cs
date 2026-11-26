namespace DocuCore.Domain.Entities;

public sealed class RecordCounter
{
    public Guid RecordTypeId { get; private set; }
    public int LastNumber { get; private set; }
    public byte[] RowVersion { get; private set; } = default!;

    private RecordCounter() { }

    public static RecordCounter Create(Guid recordTypeId)
    {
        return new RecordCounter
        {
            RecordTypeId = recordTypeId,
            LastNumber = 0
        };
    }

    public int GetNextNumber()
    {
        LastNumber++;
        return LastNumber;
    }
}
