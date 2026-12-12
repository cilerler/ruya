using System;
using System.Runtime.CompilerServices;

namespace Ruya.Services.CloudStorage.Abstractions;

/// <summary>
/// Provides utility methods for normalizing file paths for cloud storage operations.
/// </summary>
public static class PathNormalizer
{
    /// <summary>
    /// Normalizes a local file path to use forward slashes, which is the standard for cloud storage.
    /// </summary>
    /// <param name="path">The path to normalize.</param>
    /// <returns>The normalized path with forward slashes.</returns>
    /// <example>
    /// <code>
    /// // On Windows:
    /// PathNormalizer.ToCloudPath(@"folder\subfolder\file.txt");
    /// // Returns: "folder/subfolder/file.txt"
    /// </code>
    /// </example>
    public static string ToCloudPath(string path)
    {
        if (string.IsNullOrEmpty(path))
            return path;

        bool hasTrailingSeparator = path[^1] is '/' or '\\';
        string normalizedPath = string.Join(
            '/',
            path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries));

        return hasTrailingSeparator && normalizedPath.Length > 0
            ? $"{normalizedPath}/"
            : normalizedPath;
    }

    /// <summary>
    /// Combines a directory and file name, normalizing to cloud path format.
    /// </summary>
    /// <param name="directory">The directory path.</param>
    /// <param name="fileName">The file name.</param>
    /// <returns>The combined and normalized path.</returns>
    public static string CombineCloudPath(string? directory, string fileName)
    {
        if (string.IsNullOrWhiteSpace(directory))
            return fileName;

        string normalizedDirectory = directory
            .Replace('\\', '/')
            .Trim('/');

        return $"{normalizedDirectory}/{fileName}";
    }

    /// <summary>
    /// Validates and normalizes a cloud object key, rejecting empty, whitespace, or separator-only values.
    /// </summary>
    /// <param name="path">The object key or relative path to normalize.</param>
    /// <param name="parameterName">Optional parameter name for argument validation exceptions.</param>
    /// <returns>The normalized object key using forward slashes.</returns>
    public static string NormalizeObjectKey(
        string path,
        [CallerArgumentExpression(nameof(path))] string? parameterName = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path, parameterName);
        string normalized = ToCloudPath(path);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            throw new ArgumentException("File name cannot consist solely of path separators.", parameterName);
        }

        return normalized;
    }

    /// <summary>
    /// Normalizes an optional listing prefix to forward slashes while preserving <c>null</c>.
    /// </summary>
    /// <param name="prefix">The prefix to normalize, or <c>null</c>.</param>
    /// <returns>The normalized prefix, or <c>null</c> when <paramref name="prefix"/> is <c>null</c>.</returns>
    public static string? NormalizePrefix(string? prefix)
        => prefix is null ? null : ToCloudPath(prefix);
}
