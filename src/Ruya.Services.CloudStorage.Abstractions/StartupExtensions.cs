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

        ServiceLifetime lifetime = ResolveKeyedServiceLifetime(services, providerKey);
        services.Replace(ServiceDescriptor.Describe(
            typeof(ICloudFileService),
            serviceProvider => serviceProvider.GetRequiredKeyedService<ICloudFileService>(providerKey),
            lifetime));
        return services;
    }

    private static ServiceLifetime ResolveKeyedServiceLifetime(IServiceCollection services, string providerKey)
    {
        for (int i = services.Count - 1; i >= 0; i--)
        {
            ServiceDescriptor candidate = services[i];
            if (candidate.IsKeyedService &&
                candidate.ServiceType == typeof(ICloudFileService) &&
                Equals(candidate.ServiceKey, providerKey))
            {
                return candidate.Lifetime;
            }
        }

        // Fall back to Transient when called before the keyed provider is registered
        // so scoped/transient registrations are not accidentally promoted to singleton.
        return ServiceLifetime.Transient;
    }
}
