using System.Threading;
using System.Threading.Tasks;
using MediatR;

namespace CalvertKS700.Application.Common.Interfaces;

/// <summary>
/// Base interface for application services
/// </summary>
public interface IApplicationService
{
}

/// <summary>
/// Interface for commands that return a result
/// </summary>
public interface ICommand<out TResult> : IRequest<TResult>
{
}

/// <summary>
/// Interface for commands that don't return a result
/// </summary>
public interface ICommand : IRequest
{
}

/// <summary>
/// Interface for queries
/// </summary>
public interface IQuery<out TResult> : IRequest<TResult>
{
}

/// <summary>
/// Result wrapper for operations
/// </summary>
public sealed record Result<T>
{
    public bool IsSuccess { get; init; }
    public T? Value { get; init; }
    public string? Error { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];

    public static Result<T> Success(T value) => new() { IsSuccess = true, Value = value };
    public static Result<T> Failure(string error) => new() { IsSuccess = false, Error = error };
    public static Result<T> Failure(IReadOnlyList<string> errors) => new() { IsSuccess = false, Errors = errors };
}

public sealed record Result
{
    public bool IsSuccess { get; init; }
    public string? Error { get; init; }
    public IReadOnlyList<string> Errors { get; init; } = [];

    public static Result Success() => new() { IsSuccess = true };
    public static Result Failure(string error) => new() { IsSuccess = false, Error = error };
    public static Result Failure(IReadOnlyList<string> errors) => new() { IsSuccess = false, Errors = errors };
}