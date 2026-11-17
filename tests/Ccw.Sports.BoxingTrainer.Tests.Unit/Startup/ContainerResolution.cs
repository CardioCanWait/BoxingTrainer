using Microsoft.Extensions.DependencyInjection;

namespace Ccw.Sports.BoxingTrainer.Tests.Unit.Startup;

/// <summary>
/// Builds a service collection with scope and dependency validation and resolves every registered service on a worker task
/// with its own timeout. Microsoft DI can deadlock instead of throwing when singletons depend on each other through factories,
/// which froze the app at startup on a device; a resolution that does not finish within the timeout is reported as a failure
/// naming the service, so the test fails instead of hanging.
/// </summary>
public static class ContainerResolution
{
    /// <summary>Time one service may take to resolve before it is reported as stuck.</summary>
    public static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Resolves every registration of <paramref name="services"/> and returns one message per service that threw or did not
    /// finish in time. Stops at the first timeout because the blocked worker may still hold the container's locks.
    /// </summary>
    public static IReadOnlyList<string> FindFailures(IServiceCollection services, TimeSpan timeout)
    {
        var failures = new List<string>();
        ServiceProvider provider;
        try
        {
            provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        }
        catch (Exception ex)
        {
            failures.Add($"The container failed validation when it was built: {ex.Message}");
            return failures;
        }

        using (provider)
        {
            foreach (var descriptor in services.Where(d => !d.ServiceType.IsGenericTypeDefinition))
            {
                var name = Describe(descriptor);
                var work = Task.Run(() => Resolve(provider, descriptor));
                try
                {
                    if (!work.Wait(timeout))
                    {
                        failures.Add($"{name} did not resolve within {timeout.TotalSeconds:0} s (a circular dependency or a deadlock)");
                        break;
                    }
                }
                catch (AggregateException ex)
                {
                    failures.Add($"{name} failed to resolve: {ex.GetBaseException().Message} [{FirstFrame(ex.GetBaseException())}]");
                }
            }
        }

        return failures;
    }

    private static void Resolve(ServiceProvider provider, ServiceDescriptor descriptor)
    {
        using var scope = provider.CreateScope();
        if (descriptor.IsKeyedService)
        {
            ((IKeyedServiceProvider)scope.ServiceProvider).GetRequiredKeyedService(descriptor.ServiceType, descriptor.ServiceKey);
        }
        else
        {
            scope.ServiceProvider.GetServices(descriptor.ServiceType).ToList();
        }
    }

    private static string FirstFrame(Exception error) =>
        error.StackTrace?.Split('\n', 2)[0].Trim() ?? string.Empty;

    private static string Describe(ServiceDescriptor descriptor)
    {
        var key = descriptor.IsKeyedService ? $" (key '{descriptor.ServiceKey}')" : string.Empty;
        return $"{descriptor.ServiceType.FullName}{key}";
    }
}
