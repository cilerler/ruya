# Ruya.Services.CloudStorage.Azure

Azure Blob Storage provider for `Ruya.Services.CloudStorage`.

## Configuration

Add the service in `Startup.cs` or `Program.cs`:

```csharp
builder.Services.AddAzureStorageService();
```

Configure `appsettings.json`:

```json
{
  "CloudStorage": {
    "Azure": {
      "ConnectionStringKey": "AzureStorage",
      "EnsureContainerExists": false
    }
  }
}
```

`ConnectionStringKey` is a catalog entry. Supply the matching `ConnectionStrings:AzureStorage` value through an application secret provider; do not commit storage credentials to normal settings files.

`EnsureContainerExists` defaults to `true` (checks `ExistsAsync` once per container on the first write and creates missing containers if absent). Set it to `false` in production when containers are provisioned externally so writes make zero container-level calls and work with least-privilege blob-only credentials.

`NormalizeObjectKeys` defaults to `false` (only upload `targetPath` is normalized; metadata/download/delete `fileName`, list `prefix`, copy names, and signed-URL `filename` are exact blob names so keys returned by `GetFileListAsync` round-trip safely). Set `"NormalizeObjectKeys": true` if you need Windows/legacy paths such as `Passports\42.jpeg` normalized across all operations.

## Usage

Single-provider applications can inject `ICloudFileService` directly (or use `ICloudStorageFactory` when multiple providers are registered):

```csharp
public class DocumentService
{
    private readonly ICloudFileService _storage;

    public DocumentService(ICloudFileService storage)
    {
        _storage = storage;
    }

    public async Task UploadDocumentAsync(string filename, Stream content, CancellationToken cancellationToken)
    {
        // "documents" is the container name
        await _storage.UploadStreamAsync("documents", content, filename, "application/pdf", cancellationToken);
    }
}
```
