namespace MiniERP.Application.Common.Models;

public class Result
{
    public bool Succeeded { get; }
    public IReadOnlyList<string> Errors { get; }

    protected Result(bool succeeded, IReadOnlyList<string> errors)
    {
        Succeeded = succeeded;
        Errors = errors;
    }

    public static Result Ok() => new(true, Array.Empty<string>());
    public static Result Fail(params string[] errors) => new(false, errors);

    public static Result<T> Ok<T>(T value) => new(true, value, Array.Empty<string>());
    public static Result<T> Fail<T>(params string[] errors) => new(false, default, errors);
}

public sealed class Result<T> : Result
{
    public T? Value { get; }

    internal Result(bool succeeded, T? value, IReadOnlyList<string> errors) : base(succeeded, errors)
    {
        Value = value;
    }
}
