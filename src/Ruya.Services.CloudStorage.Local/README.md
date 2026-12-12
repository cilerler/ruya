# Ruya.Services.CloudStorage.Local

Local file system provider for `Ruya.Services.CloudStorage`. Ideal for development, testing, or on-premise deployments.

## Configuration

Add the service in `Startup.cs` or `Program.cs`:

```csharp
builder.Services.AddLocalStorageService();
```

Configure `appsettings.json`:

```json
{
  "CloudStorage": {
    "Local": {
      "Path": "C:\\Temp\\Storage" // Base directory for all containers
    }
  }
}
```

## Usage

In the Local provider, "containers" are mapped to subdirectories under the configured base path.

Deleting the final file removes empty child directories but always preserves the bucket root directory. File and bucket paths are constrained to the configured storage root and reparse-point traversal is rejected.

Single-provider applications can inject `ICloudFileService` directly (or use `ICloudStorageFactory` when multiple providers are registered):

```csharp
public class LocalStorageService
{
    private readonly ICloudFileService _storage;

    public LocalStorageService(ICloudFileService storage)
    {
        _storage = storage;
    }

    public async Task SaveLogAsync(string logName, string content, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(content));

        // Files will be saved to: C:\Temp\Storage\logs\{logName}
        await _storage.UploadStreamAsync("logs", stream, logName, "text/plain", cancellationToken);
    }
}
```

Logical object names are mapped to file-system paths, so both `\` and `/` are treated as directory separators across all operations and returned `CloudFileMetadata.Name` values use `/`. By default, remote providers normalize only upload `targetPath` and treat non-upload keys as exact keys unless `"NormalizeObjectKeys": true` is enabled.
