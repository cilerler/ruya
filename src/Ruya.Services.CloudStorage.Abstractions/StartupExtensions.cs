using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Ruya.Services.CloudStorage.Abstractions;

public static class StartupExtensions
{
    public static IServiceCollection AddCloudStorageFactory(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.TryAddSingleton<ICloudStorageFactory, CloudStorageFactory>();
        return services;
    }

    public static IServiceCollection AddDefaultCloudStorage(this IServiceCollection services, string providerKey)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(providerKey);

        services.Replace(ServiceDescriptor.Singleton<ICloudFileService>(
            serviceProvider => serviceProvider.GetRequiredKeyedService<ICloudFileService>(providerKey)));
        return services;
    }
}
