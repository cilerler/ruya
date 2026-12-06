using Microsoft.Extensions.Hosting;
using System;

namespace Ruya.Primitives;

public static class HostEnvironmentExtensions
{
    extension(IHostEnvironment env)
    {
        public bool IsIntegration() => env.IsEnvironment(Constants.Environments.Integration);

        public bool IsTesting() => env.IsEnvironment(Constants.Environments.Testing);
    }
}
