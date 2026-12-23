namespace MovieList.Application;

public enum ErrorKind { Invalid, Unauthorized, NotFound, Conflict, TooManyAttempts }

public sealed record Error(ErrorKind Kind, string Message);

// What a use case returns: a value, or the reason it was refused.
public sealed class Result<T>
{
    private readonly T? _value;

    private Result(T? value, Error? error) => (_value, Error) = (value, error);

    public Error? Error { get; }

    public T Value => Error is null ? _value! : throw new InvalidOperationException(Error.Message);

    public static implicit operator Result<T>(T value) => new(value, null);
    public static implicit operator Result<T>(Error error) => new(default, error);
}

// For use cases that have nothing to return.
public readonly record struct Done;
