namespace CleanArchitectureAOP.Shared.DependencyInjection;

using System.Reflection;
using Castle.DynamicProxy;
using CleanArchitectureAOP.Shared.Abstractions;
using CleanArchitectureAOP.Shared.Interceptors;
using Microsoft.Extensions.DependencyInjection;
using Scrutor;

/// <summary>
/// Extension methods for registering services with automatic interception.
/// 
/// This provides a clean way to:
/// 1. Scan and register all implementations of interfaces
/// 2. Filter to only services marked with IInterceptedService
/// 3. Wrap them with Castle DynamicProxy
/// 4. Apply logging and caching interceptors automatically
/// </summary>
public static class ServiceCollectionExtensions
{
    private static readonly ProxyGenerator ProxyGenerator = new();

    /// <summary>
    /// Registers all services implementing IInterceptedService with automatic interception.
    /// </summary>
    public static IServiceCollection AddInterceptedServices(
        this IServiceCollection services,
        Action<InterceptorConfiguration>? configureInterceptors = null,
        params Assembly[] assemblies)
    {
        if (assemblies.Length == 0)
            throw new ArgumentException("At least one assembly must be provided", nameof(assemblies));

        // Create and configure the interceptor configuration
        var config = new InterceptorConfiguration();
        configureInterceptors?.Invoke(config);
        services.AddSingleton(config);

        // Register interceptors
        services.AddSingleton<CachingInterceptor>();
        services.AddSingleton<LoggingInterceptor>();

        // Store descriptors to add proxied versions after scanning
        var descriptorsToPrxy = new List<ServiceDescriptor>();

        // Use Scrutor to scan and register services
        services.Scan(scan =>
        {
            scan.FromAssemblies(assemblies)
                .AddClasses(classes =>
                {
                    classes.AssignableTo<IInterceptedService>();
                })
                .AsImplementedInterfaces()
                .WithScopedLifetime();
        });

        // Now wrap registered services with proxies
        var interceptorServices = services
            .Where(d => d.ServiceType.GetInterfaces().Contains(typeof(IInterceptedService)))
            .ToList();

        foreach (var descriptor in interceptorServices)
        {
            var serviceType = descriptor.ServiceType;
            var implementationType = descriptor.ImplementationType;

            if (implementationType == null)
                continue;

            // Remove original descriptor
            services.Remove(descriptor);

            // Register factory that creates proxy
            var factoryMethod = CreateProxyFactoryMethod(serviceType, implementationType);
            services.AddScoped(serviceType, factoryMethod);
        }

        return services;
    }

    /// <summary>
    /// Creates a factory method that wraps service instances with Castle proxies.
    /// </summary>
    private static Func<IServiceProvider, object> CreateProxyFactoryMethod(Type serviceInterface, Type implementationType)
    {
        return provider =>
        {
            // Create the actual service instance
            var instance = ActivatorUtilities.CreateInstance(provider, implementationType);

            // Get interceptors
            var cachingInterceptor = provider.GetRequiredService<CachingInterceptor>();
            var loggingInterceptor = provider.GetRequiredService<LoggingInterceptor>();

            // Create proxy with interceptors
            var interceptors = new IInterceptor[] { loggingInterceptor, cachingInterceptor };
            var proxy = ProxyGenerator.CreateInterfaceProxyWithTarget(
                serviceInterface,
                instance,
                new ProxyGenerationOptions(),
                interceptors);

            return proxy;
        };
    }
}
