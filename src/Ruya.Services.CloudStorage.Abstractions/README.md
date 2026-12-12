# Ruya.Services.CloudStorage.Abstractions

Core abstractions for the Ruya Cloud Storage framework. It defines a unified, asynchronous, and stateless interface for managing files across various storage providers (AWS S3, Azure Blob Storage, Google Cloud Storage, Local File System).

## Features

-   **Unified Interface**: `ICloudFileService` abstracts away provider differences.
-   **Stateless Design**: Bucket/Container names are passed per operation, allowing a single instance to manage multiple containers.
-   **Single & Multi-Provider DI**: Registering any provider also registers a default unkeyed `ICloudFileService` (first registered wins, overridable via `AddDefaultCloudStorage(providerKey)`), while `ICloudStorageFactory` enables using multiple providers side by side.
-   **Async I/O**: Streaming operations use asynchronous I/O and accept cancellation tokens.
-   **Observability**: Built-in OpenTelemetry Tracing (`ActivitySource`) and Metrics (`Meter`).

## Usage

### Core Interface

The `ICloudFileService` interface provides standard file operations:

```csharp
public interface ICloudFileService
{
    Task<CloudFileMetadata> GetFileMetadataAsync(string bucketName, string fileName, CancellationToken cancellationToken = default);
    IAsyncEnumerable<CloudFileMetadata> GetFileListAsync(string bucketName, string? prefix = null, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(string bucketName, string fileName, CancellationToken cancellationToken = default);
    Task CopyFileAsync(string sourceBucketName, string sourceFileName, string destinationBucketName, string destinationFileName, CancellationToken cancellationToken = default);
    Task DownloadFileAsync(string bucketName, string fileName, Stream targetStream, CancellationToken cancellationToken = default);
    Task<CloudFileMetadata> UploadFileAsync(string bucketName, string sourcePath, string targetPath, CancellationToken cancellationToken = default);
    Task<CloudFileMetadata> UploadStreamAsync(string bucketName, Stream sourceStream, string targetPath, string contentType, CancellationToken cancellationToken = default);
    string GetSignedUploadUrl(string bucketName, string filename, string contentType, int expirationMinutes = 60);
}
```

### Object-key semantics

By default, remote providers (`Azure`, `Amazon`, `Google`) normalize `targetPath` on upload methods via `PathNormalizer.ToCloudPath` and treat all non-upload keys and prefixes (`fileName`, `prefix`, copy source and destination names, and signed upload URL `filename`) as **exact provider keys**. This preserves exact keys returned by remote listings (such as keys with double slashes like `reports//2024.pdf`) so metadata, download, delete, and copy operations never target the wrong object.

For applications migrating legacy Windows or database paths, setting `"NormalizeObjectKeys": true` on a remote provider (`CloudStorage:Azure:NormalizeObjectKeys`, `CloudStorage:Amazon:NormalizeObjectKeys`, or `CloudStorage:Google:NormalizeObjectKeys`) opts in to `PathNormalizer` normalization across all operations.

The `Local` provider always maps both `\` and `/` to its host file system and returns canonical names with `/`.

### Single-provider vs. multi-provider DI

Single-provider applications can inject `ICloudFileService` directly after registering a provider:

```csharp
public class DocumentService(ICloudFileService storage)
{
    public Task SaveAsync(Stream content, string path, CancellationToken ct)
        => storage.UploadStreamAsync("documents", content, path, "application/pdf", ct);
}
```

Multi-provider applications can inject `ICloudStorageFactory` to access specific providers by name, and optionally call `services.AddDefaultCloudStorage("Azure")` to explicitly choose which keyed provider serves unkeyed `ICloudFileService`:

```csharp
public class StorageService
{
    private readonly ICloudFileService _aws;
    private readonly ICloudFileService _azure;

    public StorageService(ICloudStorageFactory factory)
    {
        _aws = factory.GetService("Amazon");
        _azure = factory.GetService("Azure");
    }
}
```

## Observability

The libraries emit traces and metrics using `System.Diagnostics`.

-   **Metrics**:
    -   `files_uploaded` (Counter)
    -   `bytes_uploaded` (Counter)
    -   `files_downloaded` (Counter)
    -   `files_deleted` (Counter)
    -   `files_failed` (Counter)
