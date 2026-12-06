using System;

namespace Ruya.Services.DistributedLock.Abstractions.Models;

/// <summary>
/// Represents a successful lock acquisition and critical-section execution.
/// </summary>
public sealed record LockSucceeded;

/// <summary>
/// Represents a failed lock acquisition or execution.
/// </summary>
/// <param name="Status">The failure status.</param>
/// <param name="ErrorMessage">Optional error message.</param>
public sealed record LockFailed(LockStatus Status, string? ErrorMessage = null);

/// <summary>
/// Represents the result of a lock operation as a C# 15 union type.
/// </summary>
public union LockResult(LockSucceeded, LockFailed)
{
    /// <summary>
    /// Gets the status of the lock operation.
    /// </summary>
    public LockStatus Status => this switch
    {
        LockSucceeded => LockStatus.Success,
        LockFailed f => f.Status,
        _ => default
    };

    /// <summary>
    /// Gets a value indicating whether the lock operation was successful.
    /// </summary>
    public bool IsSuccess => this is LockSucceeded;

    /// <summary>
    /// Gets the error message if the operation failed.
    /// </summary>
    public string? ErrorMessage => this is LockFailed f ? f.ErrorMessage : null;

    /// <summary>
    /// Creates a successful lock result.
    /// </summary>
    public static LockResult Succeeded() => new LockSucceeded();

    /// <summary>
    /// Creates a failed lock result.
    /// </summary>
    /// <param name="status">The failure status.</param>
    /// <param name="errorMessage">Optional error message.</param>
    public static LockResult Failed(LockStatus status, string? errorMessage = null)
    {
        if (status == LockStatus.Success)
        {
            throw new ArgumentException("Cannot create a failed result with Success status.", nameof(status));
        }

        return new LockFailed(status, errorMessage);
    }

    /// <summary>
    /// Deconstructs the result into status and error message.
    /// </summary>
    public void Deconstruct(out bool isSuccess, out LockStatus status, out string? errorMessage)
    {
        isSuccess = IsSuccess;
        status = Status;
        errorMessage = ErrorMessage;
    }
}
