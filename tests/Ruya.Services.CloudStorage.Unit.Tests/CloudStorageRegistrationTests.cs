using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Ruya.Diagnostics.DistributedTracing;
using Ruya.Services.CloudStorage.Abstractions;
using Ruya.Services.CloudStorage.Amazon;
using Ruya.Services.CloudStorage.Tests.Common;
using AzureSetting = Ruya.Services.CloudStorage.Azure.Setting;
using GoogleSettings = Ruya.Services.CloudStorage.Google.StorageServiceSettings;
using LocalSettings = Ruya.Services.CloudStorage.Local.StorageServiceSettings;

namespace Ruya.Services.CloudStorage.UnitTests;

[TestClass]
public sealed class CloudStorageRegistrationTests
{
    [TestMethod]
    public void AddAmazonStorageService_WhenOnlyOneStaticCredentialIsConfigured_FailsOptionsValidation()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Amazon:AccessKey"] = "access-only"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddAmazonStorageService();
        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<Setting>>().Value);
    }

    [TestMethod]
    public void AddLocalStorageService_BindsCanonicalConfigurationSection()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Local:Path"] = "storage-root"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddLocalStorageService();
        using ServiceProvider provider = services.BuildServiceProvider();

        var settings = provider.GetRequiredService<IOptions<Ruya.Services.CloudStorage.Local.StorageServiceSettings>>().Value;
        Assert.AreEqual("storage-root", settings.Path);
    }

    [TestMethod]
    public void AddAzureStorageService_ResolvesConnectionStringThroughCatalog()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Azure:ConnectionStringKey"] = "BlobStorage",
                ["ConnectionStrings:BlobStorage"] = "UseDevelopmentStorage=true"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddAzureStorageService();
        using ServiceProvider provider = services.BuildServiceProvider();

        AzureSetting settings = provider.GetRequiredService<IOptions<AzureSetting>>().Value;
        Assert.AreEqual("BlobStorage", settings.ConnectionStringKey);
    }

    [TestMethod]
    public void AddAzureStorageService_WhenCatalogEntryIsMissing_FailsOptionsValidation()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Azure:ConnectionStringKey"] = "MissingBlobStorage"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddAzureStorageService();
        using ServiceProvider provider = services.BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<AzureSetting>>().Value);
    }

    [TestMethod]
    public void AddAzureStorageService_WithExplicitConfiguration_ResolvesWithoutGlobalConfigurationRegistration()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Azure:ConnectionStringKey"] = "BlobStorage",
                ["ConnectionStrings:BlobStorage"] = "UseDevelopmentStorage=true"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAzureStorageService(configuration);
        using ServiceProvider provider = services.BuildServiceProvider();

        ICloudFileService client = provider.GetRequiredKeyedService<ICloudFileService>(AzureSetting.ProviderName);

        Assert.IsInstanceOfType<Ruya.Services.CloudStorage.Azure.Client>(client);
        Assert.IsNull(provider.GetService<IConfiguration>());
    }

    [TestMethod]
    public void AddGoogleStorageService_BindsHierarchicalSecretCredential()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Google:Credential:type"] = "service_account",
                ["CloudStorage:Google:Credential:project_id"] = "local-test"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddGoogleStorageService();
        using ServiceProvider provider = services.BuildServiceProvider();

        GoogleSettings settings = provider.GetRequiredService<IOptions<GoogleSettings>>().Value;
        StringAssert.Contains(settings.Credential, "service_account");
        StringAssert.Contains(settings.Credential, "local-test");
    }

    [TestMethod]
    public void AddAzureStorageService_RegistersDefaultUnkeyedClient()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Azure:ConnectionStringKey"] = "BlobStorage",
                ["ConnectionStrings:BlobStorage"] = "UseDevelopmentStorage=true"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddLogging();
        services.AddAzureStorageService();
        using ServiceProvider provider = services.BuildServiceProvider();

        ICloudFileService unkeyed = provider.GetRequiredService<ICloudFileService>();
        ICloudFileService keyed = provider.GetRequiredKeyedService<ICloudFileService>(AzureSetting.ProviderName);

        Assert.AreSame(keyed, unkeyed);
        Assert.IsInstanceOfType<Ruya.Services.CloudStorage.Azure.Client>(unkeyed);
        string exactUrl = unkeyed.GetSignedUploadUrl("passports-container", @"Passports\42.jpeg", "image/jpeg");
        StringAssert.Contains(exactUrl, "/passports-container/Passports%5C42.jpeg");
    }

    [TestMethod]
    public void AddAzureStorageService_WhenNormalizeObjectKeysEnabled_NormalizesNonUploadKeysForBothOverloads()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Azure:ConnectionStringKey"] = "BlobStorage",
                ["CloudStorage:Azure:NormalizeObjectKeys"] = "true",
                ["ConnectionStrings:BlobStorage"] = "UseDevelopmentStorage=true"
            })
            .Build();

        var globalServices = new ServiceCollection();
        globalServices.AddSingleton(configuration);
        globalServices.AddLogging();
        globalServices.AddAzureStorageService();
        using ServiceProvider globalProvider = globalServices.BuildServiceProvider();

        string globalUrl = globalProvider.GetRequiredService<ICloudFileService>()
            .GetSignedUploadUrl("passports-container", @"Passports\42.jpeg", "image/jpeg");
        StringAssert.Contains(globalUrl, "/passports-container/Passports/42.jpeg");

        var explicitServices = new ServiceCollection();
        explicitServices.AddLogging();
        explicitServices.AddAzureStorageService(configuration);
        using ServiceProvider explicitProvider = explicitServices.BuildServiceProvider();

        string explicitUrl = explicitProvider.GetRequiredService<ICloudFileService>()
            .GetSignedUploadUrl("passports-container", @"Passports\42.jpeg", "image/jpeg");
        StringAssert.Contains(explicitUrl, "/passports-container/Passports/42.jpeg");
    }

    [TestMethod]
    public void AddAzureStorageService_WithExplicitConfiguration_RegistersDefaultUnkeyedClient()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Azure:ConnectionStringKey"] = "BlobStorage",
                ["ConnectionStrings:BlobStorage"] = "UseDevelopmentStorage=true"
            })
            .Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddAzureStorageService(configuration);
        using ServiceProvider provider = services.BuildServiceProvider();

        ICloudFileService unkeyed = provider.GetRequiredService<ICloudFileService>();
        ICloudFileService keyed = provider.GetRequiredKeyedService<ICloudFileService>(AzureSetting.ProviderName);

        Assert.AreSame(keyed, unkeyed);
        string sasUrl = unkeyed.GetSignedUploadUrl("docs", "Docs/1.pdf", "application/pdf");
        StringAssert.Contains(sasUrl, "/docs/Docs/1.pdf");
    }

    [TestMethod]
    public void AddAmazonAndLocalStorageService_RegisterDefaultUnkeyedClient()
    {
        IConfiguration amazonConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Amazon:Region"] = "us-east-1"
            })
            .Build();
        var amazonServices = new ServiceCollection();
        amazonServices.AddSingleton(amazonConfiguration);
        amazonServices.AddLogging();
        amazonServices.AddAmazonStorageService();
        using ServiceProvider amazonProvider = amazonServices.BuildServiceProvider();

        Assert.AreSame(
            amazonProvider.GetRequiredKeyedService<ICloudFileService>(Setting.ProviderName),
            amazonProvider.GetRequiredService<ICloudFileService>());

        IConfiguration localConfiguration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Local:Path"] = "storage-root"
            })
            .Build();
        var localServices = new ServiceCollection();
        localServices.AddSingleton(localConfiguration);
        localServices.AddLogging();
        localServices.AddSingleton<IMeterFactory, StubMeterFactory>();
        localServices.AddSingleton<IDistributedTracing, StubDistributedTracing>();
        localServices.AddLocalStorageService();
        using ServiceProvider localProvider = localServices.BuildServiceProvider();

        Assert.AreSame(
            localProvider.GetRequiredKeyedService<ICloudFileService>(LocalSettings.ProviderName),
            localProvider.GetRequiredService<ICloudFileService>());
    }

    [TestMethod]
    public void MultiProviderRegistration_FirstProviderWinsUnlessOverriddenWithAddDefaultCloudStorage()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Azure:ConnectionStringKey"] = "BlobStorage",
                ["ConnectionStrings:BlobStorage"] = "UseDevelopmentStorage=true",
                ["CloudStorage:Local:Path"] = "storage-root"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddLogging();
        services.AddSingleton<IMeterFactory, StubMeterFactory>();
        services.AddSingleton<IDistributedTracing, StubDistributedTracing>();
        services.AddAzureStorageService();
        services.AddLocalStorageService();

        using ServiceProvider firstWinsProvider = services.BuildServiceProvider();
        Assert.IsInstanceOfType<Ruya.Services.CloudStorage.Azure.Client>(
            firstWinsProvider.GetRequiredService<ICloudFileService>());

        services.AddDefaultCloudStorage(LocalSettings.ProviderName);
        using ServiceProvider overriddenProvider = services.BuildServiceProvider();
        Assert.IsInstanceOfType<Ruya.Services.CloudStorage.Local.Client>(
            overriddenProvider.GetRequiredService<ICloudFileService>());
    }

    [TestMethod]
    public void AddAzureStorageService_WhenCustomDefaultServiceAlreadyRegistered_PreservesCustomService()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CloudStorage:Azure:ConnectionStringKey"] = "BlobStorage",
                ["ConnectionStrings:BlobStorage"] = "UseDevelopmentStorage=true"
            })
            .Build();

        var customService = new FakeCloudFileService();
        var services = new ServiceCollection();
        services.AddSingleton(configuration);
        services.AddLogging();
        services.AddSingleton<ICloudFileService>(customService);
        services.AddAzureStorageService();

        using ServiceProvider provider = services.BuildServiceProvider();
        Assert.AreSame(customService, provider.GetRequiredService<ICloudFileService>());
        Assert.IsInstanceOfType<Ruya.Services.CloudStorage.Azure.Client>(
            provider.GetRequiredKeyedService<ICloudFileService>(AzureSetting.ProviderName));
    }

    [TestMethod]
    public void AddDefaultCloudStorage_WhenKeyedProviderIsTransient_PreservesTransientLifetime()
    {
        var services = new ServiceCollection();
        services.AddKeyedTransient<ICloudFileService, TrackingCloudFileService>("Transient");
        services.AddDefaultCloudStorage("Transient");

        using ServiceProvider provider = services.BuildServiceProvider();
        ICloudFileService first = provider.GetRequiredService<ICloudFileService>();
        ICloudFileService second = provider.GetRequiredService<ICloudFileService>();

        Assert.AreNotSame(first, second);
    }

    [TestMethod]
    public void AddDefaultCloudStorage_WhenKeyedProviderIsScoped_PreservesScopedLifetimeAndScopeValidation()
    {
        var services = new ServiceCollection();
        services.AddKeyedScoped<ICloudFileService, TrackingCloudFileService>("Scoped");
        services.AddDefaultCloudStorage("Scoped");

        using ServiceProvider provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        Assert.Throws<InvalidOperationException>(() => provider.GetRequiredService<ICloudFileService>());

        ICloudFileService scope1First;
        using (IServiceScope scope1 = provider.CreateScope())
        {
            scope1First = scope1.ServiceProvider.GetRequiredService<ICloudFileService>();
            ICloudFileService scope1Second = scope1.ServiceProvider.GetRequiredService<ICloudFileService>();
            ICloudFileService keyed = scope1.ServiceProvider.GetRequiredKeyedService<ICloudFileService>("Scoped");

            Assert.AreSame(scope1First, scope1Second);
            Assert.AreSame(keyed, scope1First);
        }

        using IServiceScope scope2 = provider.CreateScope();
        ICloudFileService scope2First = scope2.ServiceProvider.GetRequiredService<ICloudFileService>();
        Assert.AreNotSame(scope1First, scope2First);
    }

    [TestMethod]
    public void AddDefaultCloudStorage_WhenCalledBeforeKeyedTransientRegistration_DoesNotCacheAsSingleton()
    {
        var services = new ServiceCollection();
        services.AddDefaultCloudStorage("LaterTransient");
        services.AddKeyedTransient<ICloudFileService, TrackingCloudFileService>("LaterTransient");

        using ServiceProvider provider = services.BuildServiceProvider();
        ICloudFileService first = provider.GetRequiredService<ICloudFileService>();
        ICloudFileService second = provider.GetRequiredService<ICloudFileService>();

        Assert.AreNotSame(first, second);
    }

    private sealed class TrackingCloudFileService : FakeCloudFileService
    {
    }
}
