namespace Shared.Contracts.Common;

/// <summary>
/// Represents the result of an operation
/// </summary>
public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error Error { get; }

    protected Result(bool isSuccess, Error error)
    {
        if (isSuccess && error != Error.None)
            throw new InvalidOperationException("Success result cannot have an error");

        if (!isSuccess && error == Error.None)
            throw new InvalidOperationException("Failure result must have an error");

        IsSuccess = isSuccess;
        Error = error;
    }

    public static Result Success() => new(true, Error.None);
    public static Result Failure(Error error) => new(false, error);
    public static Result<TValue> Success<TValue>(TValue value) => new(value, true, Error.None);
    public static Result<TValue> Failure<TValue>(Error error) => new(default, false, error);

    public static Result<TValue> Create<TValue>(TValue? value) =>
        value is not null ? Success(value) : Failure<TValue>(Error.NullValue);
}

/// <summary>
/// Represents the result of an operation with a value
/// </summary>
public class Result<TValue> : Result
{
    private readonly TValue? _value;

    public TValue Value => IsSuccess
        ? _value!
        : throw new InvalidOperationException("Cannot access value of a failed result");

    protected internal Result(TValue? value, bool isSuccess, Error error)
        : base(isSuccess, error)
    {
        _value = value;
    }

    public static new Result<TValue> Success(TValue value) => new(value, true, Error.None);
    public static new Result<TValue> Failure(Error error) => new(default, false, error);

    public static implicit operator Result<TValue>(TValue? value) => Create(value);
}

/// <summary>
/// Represents an error
/// </summary>
public record Error(string Code, string Message)
{
    public static readonly Error None = new(string.Empty, string.Empty);
    public static readonly Error NullValue = new("Error.NullValue", "The specified result value is null.");
    
    public static Error NotFound(string entityName, object id) => 
        new($"{entityName}.NotFound", $"{entityName} with ID '{id}' was not found.");
    
    public static Error Validation(string propertyName, string message) => 
        new($"Validation.{propertyName}", message);
    
    public static Error Conflict(string message) => 
        new("Error.Conflict", message);
    
    public static Error Unauthorized(string message = "Unauthorized access") => 
        new("Error.Unauthorized", message);
    
    public static Error Forbidden(string message = "Forbidden") => 
        new("Error.Forbidden", message);
}

/// <summary>
/// Validation error with multiple details
/// </summary>
public sealed record ValidationError : Error
{
    public ValidationError(Error[] errors)
        : base("Validation.Error", "One or more validation errors occurred")
    {
        Errors = errors;
    }

    public Error[] Errors { get; }

    public static ValidationError FromResults(params Result[] results)
    {
        var errors = results
            .Where(r => r.IsFailure)
            .Select(r => r.Error)
            .ToArray();

        return new ValidationError(errors);
    }
}
