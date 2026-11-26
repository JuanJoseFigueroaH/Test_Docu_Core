using System.Diagnostics.CodeAnalysis;

namespace DocuCore.Application.Common;

[SuppressMessage("Design", "CA1000:Do not declare static members on generic types", Justification = "Factory pattern for Result<T> is idiomatic and widely accepted.")]
public sealed class Result<T>
{
    public T? Data { get; }
    public bool IsSuccess { get; }
    public string? ErrorCode { get; }
    public string? ErrorMessage { get; }

    private Result(T data)
    {
        Data = data;
        IsSuccess = true;
    }

    private Result(string errorCode, string errorMessage)
    {
        IsSuccess = false;
        ErrorCode = errorCode;
        ErrorMessage = errorMessage;
    }

    public static Result<T> Success(T data) => new(data);
    public static Result<T> Failure(string errorCode, string errorMessage) => new(errorCode, errorMessage);
}
