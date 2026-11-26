namespace DocuCore.Domain.ValueObjects;

public sealed record ConsecutiveCode
{
    public string Prefix { get; }
    public int Number { get; }
    public string Value { get; }

    public ConsecutiveCode(string prefix, int number)
    {
        if (string.IsNullOrWhiteSpace(prefix))
            throw new ArgumentException("Prefix cannot be empty.", nameof(prefix));
        if (number <= 0)
            throw new ArgumentOutOfRangeException(nameof(number), "Number must be positive.");

        Prefix = prefix.ToUpperInvariant();
        Number = number;
        Value = $"{Prefix}-{Number:D6}";
    }

    public override string ToString() => Value;
}
