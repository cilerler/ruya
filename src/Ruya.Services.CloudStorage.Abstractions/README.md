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

All object-key and prefix inputs (`targetPath` on uploads, `fileName` on metadata/download/delete, `prefix` on listing, copy source and destination names, and `filename` on signed upload URLs) are normalized via `PathNormalizer.ToCloudPath` across providers. Windows backslashes (`Passports\42.jpeg`) and forward slashes (`Passports/42.jpeg`) resolve consistently to canonical `/` keys so legacy database paths round-trip cleanly.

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
