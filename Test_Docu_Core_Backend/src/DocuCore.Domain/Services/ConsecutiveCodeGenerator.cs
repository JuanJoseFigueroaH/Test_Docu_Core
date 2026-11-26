using DocuCore.Domain.ValueObjects;

namespace DocuCore.Domain.Services;

public static class ConsecutiveCodeGenerator
{
    public static ConsecutiveCode Generate(string prefix, int nextNumber)
    {
        return new ConsecutiveCode(prefix, nextNumber);
    }
}
