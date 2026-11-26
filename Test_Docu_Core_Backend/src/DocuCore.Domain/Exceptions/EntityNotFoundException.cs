namespace DocuCore.Domain.Exceptions;

public sealed class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityName, object id)
        : base("ENTITY_NOT_FOUND", $"{entityName} with identifier '{id}' was not found.")
    {
    }
}
