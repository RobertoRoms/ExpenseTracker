namespace ExpenseTracker.Application.Common;

/// <summary>
/// Outcome of an application use case. Carries an <see cref="ErrorType"/> so the API layer
/// can map failures to HTTP status codes without knowing any business rule.
/// </summary>
public sealed class OperationResult<T>
{
    public bool IsSuccess { get; }
    public T? Value { get; }
    public string Error { get; }
    public ErrorType ErrorType { get; }

    private OperationResult(bool isSuccess, T? value, string error, ErrorType errorType)
        => (IsSuccess, Value, Error, ErrorType) = (isSuccess, value, error, errorType);

    public static OperationResult<T> Success(T value) => new(true, value, string.Empty, ErrorType.None);

    public static OperationResult<T> Failure(ErrorType errorType, string error) => new(false, default, error, errorType);
}
