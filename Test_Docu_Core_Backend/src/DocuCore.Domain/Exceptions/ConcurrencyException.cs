namespace DocuCore.Domain.Exceptions;

public sealed class ConcurrencyException : DomainException
{
    public ConcurrencyException(string message)
        : base("CONCURRENCY_CONFLICT", message)
    {
    }
}
