using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Google;
using Google.Api.Gax;
using Google.Cloud.Storage.V1;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Ruya.Diagnostics.DistributedTracing;
using Ruya.Services.CloudStorage.Abstractions;
using Ruya.Services.CloudStorage.Google;
using Ruya.Services.CloudStorage.UnitTests;
using GoogleObject = Google.Apis.Storage.v1.Data.Object;
using GoogleObjects = Google.Apis.Storage.v1.Data.Objects;

namespace Ruya.Services.CloudStorage.Google.Integration.Tests;

/// <summary>
/// Unit tests for Google Cloud Storage client.
/// Unit tests for configuration, path handling, and client ownership behavior.
/// </summary>
[TestClass]
public class GoogleClientTests
{
    #region Setting Tests

    [TestMethod]
    public void Setting_ProviderName_IsGoogle()
    {
        Assert.AreEqual("Google", StorageServiceSettings.ProviderName);
    }

    [TestMethod]
    public void Setting_ConfigurationSectionName_IsCloudStorageGoogle()
    {
        Assert.AreEqual("CloudStorage:Google", StorageServiceSettings.ConfigurationSectionName);
    }

    #endregion

    #region Path Normalization Tests

    [TestMethod]
    public void PathNormalization_WindowsPathShouldBeConvertedToForwardSlashes()
    {
        var windowsPath = @"folder\subfolder\file.txt";
        var expectedCloudPath = "folder/subfolder/file.txt";

        var destinationFileName = PathNormalizer.ToCloudPath(windowsPath);

        // Assert
        Assert.AreEqual(expectedCloudPath, destinationFileName);
    }

    [TestMethod]
    public void PathNormalization_AlreadyForwardSlashes_RemainsUnchanged()
    {
        var cloudPath = "folder/subfolder/file.txt";

        var destinationFileName = PathNormalizer.ToCloudPath(cloudPath);

        Assert.AreEqual(cloudPath, destinationFileName);
    }

    [TestMethod]
    public void PathNormalization_FileInRoot_NoLeadingSlash()
    {
        var rootFile = "file.txt";

        var destinationFileName = PathNormalizer.ToCloudPath(rootFile);

        Assert.AreEqual(rootFile, destinationFileName);
    }

    [TestMethod]
    public async Task GetFileMetadataAsync_WhenNormalizeObjectKeysEnabled_NormalizesPathSeparators()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        string? capturedObjectName = null;
        storageClient
            .Setup(client => client.GetObjectAsync(
                "bucket",
                It.IsAny<string>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, string, GetObjectOptions?, CancellationToken>((_, objectName, _, _) => capturedObjectName = objectName)
            .ReturnsAsync(new GoogleObject
            {
                Bucket = "bucket",
                Name = "Passports/42.jpeg",
                Size = 10,
                ContentType = "image/jpeg"
            });
        using var meter = new Meter($"{nameof(GoogleClientTests)}.MetaNorm.{Guid.NewGuid():N}");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false, normalizeObjectKeys: true);

        CloudFileMetadata metadata = await client.GetFileMetadataAsync("bucket", @"Passports\42.jpeg");

        Assert.AreEqual("Passports/42.jpeg", capturedObjectName);
        Assert.AreEqual("Passports/42.jpeg", metadata.Name);
    }

    [TestMethod]
    public async Task DownloadFileAsync_WhenNormalizeObjectKeysEnabled_NormalizesPathSeparators()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        string? capturedObjectName = null;
        storageClient
            .Setup(client => client.DownloadObjectAsync(
                "bucket",
                It.IsAny<string>(),
                It.IsAny<Stream>(),
                null,
                It.IsAny<CancellationToken>(),
                null))
            .Callback<string, string, Stream, DownloadObjectOptions?, CancellationToken, IProgress<global::Google.Apis.Download.IDownloadProgress>?>(
                (_, objectName, _, _, _, _) => capturedObjectName = objectName)
            .ReturnsAsync(new GoogleObject());
        using var meter = new Meter($"{nameof(GoogleClientTests)}.DownNorm.{Guid.NewGuid():N}");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false, normalizeObjectKeys: true);
        using var target = new MemoryStream();

        await client.DownloadFileAsync("bucket", @"Passports\42.jpeg", target);

        Assert.AreEqual("Passports/42.jpeg", capturedObjectName);
    }

    [TestMethod]
    public async Task DeleteFileAsync_WhenNormalizeObjectKeysEnabled_NormalizesPathSeparators()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        string? capturedObjectName = null;
        storageClient
            .Setup(client => client.DeleteObjectAsync(
                "bucket",
                It.IsAny<string>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, string, DeleteObjectOptions?, CancellationToken>((_, objectName, _, _) => capturedObjectName = objectName)
            .Returns(Task.CompletedTask);
        using var meter = new Meter($"{nameof(GoogleClientTests)}.DelNorm.{Guid.NewGuid():N}");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false, normalizeObjectKeys: true);

        await client.DeleteFileAsync("bucket", @"Passports\42.jpeg");

        Assert.AreEqual("Passports/42.jpeg", capturedObjectName);
    }

    [TestMethod]
    public async Task CopyFileAsync_WhenNormalizeObjectKeysEnabled_NormalizesSourceAndDestinationPathSeparators()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        string? capturedSource = null;
        string? capturedDest = null;
        storageClient
            .Setup(client => client.CopyObjectAsync(
                "source-bucket",
                It.IsAny<string>(),
                "dest-bucket",
                It.IsAny<string>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, string, string, string, CopyObjectOptions?, CancellationToken>(
                (_, sourceObjectName, _, destObjectName, _, _) =>
                {
                    capturedSource = sourceObjectName;
                    capturedDest = destObjectName;
                })
            .ReturnsAsync(new GoogleObject());
        using var meter = new Meter($"{nameof(GoogleClientTests)}.CopyNorm.{Guid.NewGuid():N}");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false, normalizeObjectKeys: true);

        await client.CopyFileAsync("source-bucket", @"Passports\42.jpeg", "dest-bucket", @"Archive\42.jpeg");

        Assert.AreEqual("Passports/42.jpeg", capturedSource);
        Assert.AreEqual("Archive/42.jpeg", capturedDest);
    }

    [TestMethod]
    public async Task GetFileListAsync_WhenNormalizeObjectKeysEnabled_NormalizesPrefixSeparators()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        string? capturedPrefix = null;
        var enumerator = new Mock<IAsyncEnumerator<GoogleObject>>();
        enumerator.Setup(e => e.MoveNextAsync()).ReturnsAsync(false);
        var fileList = new Mock<PagedAsyncEnumerable<GoogleObjects, GoogleObject>>();
        fileList
            .Setup(list => list.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns(enumerator.Object);
        storageClient
            .Setup(client => client.ListObjectsAsync("bucket", It.IsAny<string?>(), It.IsAny<ListObjectsOptions>()))
            .Callback<string, string?, ListObjectsOptions>((_, prefix, _) => capturedPrefix = prefix)
            .Returns(fileList.Object);
        using var meter = new Meter($"{nameof(GoogleClientTests)}.ListNorm.{Guid.NewGuid():N}");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false, normalizeObjectKeys: true);

        await foreach (CloudFileMetadata _ in client.GetFileListAsync("bucket", @"Passports\"))
        {
        }

        Assert.AreEqual("Passports/", capturedPrefix);
    }

    [TestMethod]
    public void GetSignedUploadUrl_WhenNormalizeObjectKeysEnabled_NormalizesPathSeparators()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        using var meter = new Meter($"{nameof(GoogleClientTests)}.SignedNorm.{Guid.NewGuid():N}");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false, normalizeObjectKeys: true);

        string url = client.GetSignedUploadUrl("bucket", @"Passports\42.jpeg", "image/jpeg");

        StringAssert.Contains(url, "Passports/42.jpeg");
        Assert.IsFalse(url.Contains('\\'));
    }

    [TestMethod]
    public async Task GetFileListThenDeleteFileAsync_ByDefault_PreservesExactListedKey()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        var listedObject = new GoogleObject { Bucket = "bucket", Name = "reports//2024.pdf", Size = 42 };
        var enumerator = new Mock<IAsyncEnumerator<GoogleObject>>();
        enumerator
            .SetupSequence(e => e.MoveNextAsync())
            .ReturnsAsync(true)
            .ReturnsAsync(false);
        enumerator.SetupGet(e => e.Current).Returns(listedObject);
        var fileList = new Mock<PagedAsyncEnumerable<GoogleObjects, GoogleObject>>();
        fileList
            .Setup(list => list.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns(enumerator.Object);
        storageClient
            .Setup(client => client.ListObjectsAsync("bucket", null, It.IsAny<ListObjectsOptions>()))
            .Returns(fileList.Object);

        string? deletedObjectName = null;
        storageClient
            .Setup(client => client.DeleteObjectAsync(
                "bucket",
                It.IsAny<string>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, string, DeleteObjectOptions?, CancellationToken>((_, objectName, _, _) => deletedObjectName = objectName)
            .Returns(Task.CompletedTask);

        using var meter = new Meter($"{nameof(GoogleClientTests)}.ListDelete.{Guid.NewGuid():N}");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false);

        var listed = new List<CloudFileMetadata>();
        await foreach (CloudFileMetadata item in client.GetFileListAsync("bucket"))
        {
            listed.Add(item);
            await client.DeleteFileAsync("bucket", item.Name);
        }

        Assert.AreEqual(1, listed.Count);
        Assert.AreEqual("reports//2024.pdf", listed[0].Name);
        Assert.AreEqual("reports//2024.pdf", deletedObjectName);
    }

    [TestMethod]
    public async Task NonUploadOperations_ByDefault_PreserveExactKeysAndPrefixes()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        string? capturedObjectName = null;
        string? capturedPrefix = null;
        storageClient
            .Setup(client => client.GetObjectAsync(
                "bucket",
                It.IsAny<string>(),
                null,
                It.IsAny<CancellationToken>()))
            .Callback<string, string, GetObjectOptions?, CancellationToken>((_, objectName, _, _) => capturedObjectName = objectName)
            .ReturnsAsync(new GoogleObject { Bucket = "bucket", Name = "reports//2024.pdf", Size = 10 });
        var enumerator = new Mock<IAsyncEnumerator<GoogleObject>>();
        enumerator.Setup(e => e.MoveNextAsync()).ReturnsAsync(false);
        var fileList = new Mock<PagedAsyncEnumerable<GoogleObjects, GoogleObject>>();
        fileList
            .Setup(list => list.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns(enumerator.Object);
        storageClient
            .Setup(client => client.ListObjectsAsync("bucket", It.IsAny<string?>(), It.IsAny<ListObjectsOptions>()))
            .Callback<string, string?, ListObjectsOptions>((_, prefix, _) => capturedPrefix = prefix)
            .Returns(fileList.Object);

        using var meter = new Meter($"{nameof(GoogleClientTests)}.ExactDefault.{Guid.NewGuid():N}");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false);

        _ = await client.GetFileMetadataAsync("bucket", "reports//2024.pdf");
        await foreach (CloudFileMetadata _ in client.GetFileListAsync("bucket", "reports//"))
        {
        }

        Assert.AreEqual("reports//2024.pdf", capturedObjectName);
        Assert.AreEqual("reports//", capturedPrefix);
    }

    #endregion

    #region Logging Tests

    [TestMethod]
    public async Task GetFileMetadataAsync_WhenObjectIsMissing_EmitsStableNotFoundEventId()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        var apiException = new GoogleApiException("storage", "not found")
        {
            HttpStatusCode = HttpStatusCode.NotFound
        };
        storageClient
            .Setup(client => client.GetObjectAsync(
                "bucket",
                "missing.txt",
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(apiException);
        var logger = new Mock<ILogger<Client>>();
        using var meter = new Meter($"{nameof(GoogleClientTests)}.Logging");
        using Client client = CreateClient(
            storageClient.Object,
            meter,
            ownsStorageClient: false,
            logger.Object);

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            client.GetFileMetadataAsync("bucket", "missing.txt"));

#pragma warning disable CA1873 // Moq expression matchers are not evaluated as production log arguments.
        logger.Verify(
            candidate => candidate.Log(
                LogLevel.Information,
                It.Is<EventId>(eventId => eventId.Id == 8300 && eventId.Name == "GoogleMetadataNotFound"),
                It.IsAny<It.IsAnyType>(),
                null,
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
#pragma warning restore CA1873
    }

    [TestMethod]
    public async Task GetFileMetadataAsync_WhenNonGoogleFailureOccurs_RecordsAndLogsFailure()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        storageClient
            .Setup(client => client.GetObjectAsync(
                "bucket",
                "file.txt",
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("client failure"));
        var logger = new Mock<ILogger<Client>>();
        string meterName = $"{nameof(GoogleClientTests)}.MetadataFailure.{Guid.NewGuid():N}";
        using var meter = new Meter(meterName);
        using var collector = new MetricCollector(meterName, "files_failed");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false, logger.Object);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.GetFileMetadataAsync("bucket", "file.txt"));

        Assert.AreEqual(1, collector.Sum);
#pragma warning disable CA1873 // Moq expression matchers are not evaluated as production log arguments.
        logger.Verify(
            candidate => candidate.Log(
                LogLevel.Error,
                It.Is<EventId>(eventId => eventId.Id == 8301 && eventId.Name == "GoogleMetadataFailed"),
                It.IsAny<It.IsAnyType>(),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
#pragma warning restore CA1873
    }

    [TestMethod]
    public async Task GetFileMetadataAsync_WhenCallerCancels_DoesNotRecordFailure()
    {
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        storageClient
            .Setup(client => client.GetObjectAsync(
                "bucket",
                "file.txt",
                null,
                It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException(cancellation.Token));
        string meterName = $"{nameof(GoogleClientTests)}.MetadataCancellation.{Guid.NewGuid():N}";
        using var meter = new Meter(meterName);
        using var collector = new MetricCollector(meterName, "files_failed");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false);

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            client.GetFileMetadataAsync("bucket", "file.txt", cancellation.Token));

        Assert.AreEqual(0, collector.Sum);
    }

    [TestMethod]
    public async Task GetFileListAsync_WhenEnumerationFails_RecordsFailure()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        var fileList = new Mock<PagedAsyncEnumerable<GoogleObjects, GoogleObject>>();
        fileList
            .Setup(list => list.GetAsyncEnumerator(It.IsAny<CancellationToken>()))
            .Returns(() => new ThrowingAsyncEnumerator<GoogleObject>(new InvalidOperationException("enumeration failed")));
        storageClient
            .Setup(client => client.ListObjectsAsync("bucket", null, It.IsAny<ListObjectsOptions>()))
            .Returns(fileList.Object);
        string meterName = $"{nameof(GoogleClientTests)}.ListFailure.{Guid.NewGuid():N}";
        using var meter = new Meter(meterName);
        using var collector = new MetricCollector(meterName, "files_failed");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false);

        await Assert.ThrowsAsync<InvalidOperationException>(async () =>
        {
            await foreach (CloudFileMetadata _ in client.GetFileListAsync("bucket"))
            {
                Assert.Fail("The failing enumerator must not yield an item.");
            }
        });

        Assert.AreEqual(1, collector.Sum);
    }

    [TestMethod]
    public async Task UploadFileAsync_WhenSourceCannotBeOpened_RecordsFailure()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        string meterName = $"{nameof(GoogleClientTests)}.UploadFileFailure.{Guid.NewGuid():N}";
        using var meter = new Meter(meterName);
        using var collector = new MetricCollector(meterName, "files_failed");
        using Client client = CreateClient(storageClient.Object, meter, ownsStorageClient: false);

        await Assert.ThrowsAsync<FileNotFoundException>(() =>
            client.UploadFileAsync("bucket", Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}"), "file.txt"));

        Assert.AreEqual(1, collector.Sum);
    }

    #endregion

    #region Ownership Tests

    [TestMethod]
    public void Dispose_WhenStorageClientIsInjected_DoesNotDisposeIt()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        using var meter = new Meter($"{nameof(GoogleClientTests)}.Injected");
        var client = CreateClient(storageClient.Object, meter, ownsStorageClient: false);

        client.Dispose();

        storageClient.Verify(candidate => candidate.Dispose(), Times.Never);
    }

    [TestMethod]
    public void Dispose_WhenStorageClientIsOwned_DisposesItExactlyOnce()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        using var meter = new Meter($"{nameof(GoogleClientTests)}.Owned");
        var client = CreateClient(storageClient.Object, meter, ownsStorageClient: true);

        client.Dispose();
        client.Dispose();

        storageClient.Verify(candidate => candidate.Dispose(), Times.Once);
    }

    [TestMethod]
    public void Constructor_WhenOwnedClientInitializationFails_DisposesStorageClient()
    {
        Mock<StorageClient> storageClient = CreateStorageClientMock();
        var logger = new Mock<ILogger<Client>>();
        var tracing = new Mock<IDistributedTracing>();
        var meterFactory = new Mock<IMeterFactory>();
        meterFactory
            .Setup(factory => factory.Create(It.IsAny<MeterOptions>()))
            .Throws(new InvalidOperationException("meter creation failed"));
        UrlSigner signer = UrlSigner.FromBlobSigner(Mock.Of<UrlSigner.IBlobSigner>());
        IOptions<StorageServiceSettings> options = Options.Create(new StorageServiceSettings
        {
            Credential = "unused-by-injected-clients"
        });

        Assert.ThrowsExactly<InvalidOperationException>(() => new Client(
            logger.Object,
            tracing.Object,
            meterFactory.Object,
            options,
            storageClient.Object,
            signer,
            ownsStorageClient: true));

        storageClient.Verify(candidate => candidate.Dispose(), Times.Once);
    }

    private static Mock<StorageClient> CreateStorageClientMock() => new();

    private static Client CreateClient(
        StorageClient storageClient,
        Meter meter,
        bool ownsStorageClient,
        ILogger<Client>? logger = null,
        UrlSigner? urlSigner = null,
        bool normalizeObjectKeys = false)
    {
        logger ??= Mock.Of<ILogger<Client>>();
        var tracing = new Mock<IDistributedTracing>();
        var meterFactory = new Mock<IMeterFactory>();
        meterFactory
            .Setup(factory => factory.Create(It.IsAny<MeterOptions>()))
            .Returns(meter);
        UrlSigner signer = urlSigner ?? CreateStubUrlSigner();
        IOptions<StorageServiceSettings> options = Options.Create(new StorageServiceSettings
        {
            Credential = "unused-by-injected-clients",
            NormalizeObjectKeys = normalizeObjectKeys
        });

        return new Client(
            logger,
            tracing.Object,
            meterFactory.Object,
            options,
            storageClient,
            signer,
            ownsStorageClient);
    }

    private static UrlSigner CreateStubUrlSigner()
    {
        var signer = new Mock<UrlSigner.IBlobSigner>();
        signer.SetupGet(s => s.Id).Returns("service-account@test.iam.gserviceaccount.com");
        signer.SetupGet(s => s.Algorithm).Returns("GOOG4-RSA-SHA256");
        signer
            .Setup(s => s.CreateSignature(It.IsAny<byte[]>(), It.IsAny<UrlSigner.BlobSignerParameters>()))
            .Returns("c2lnbmF0dXJl");
        return UrlSigner.FromBlobSigner(signer.Object);
    }

    #endregion
}
