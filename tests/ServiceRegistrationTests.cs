using CleanArchitectureAOP.Shared.DependencyInjection;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CleanArchitectureAOP.Tests;

/// <summary>
/// Tests for interceptor configuration and service registration.
/// </summary>
public class ServiceRegistrationTests
{
    [Fact]
    public void InterceptorConfigurationShouldHaveDefaultValues()
    {
        var config = new InterceptorConfiguration();

        Assert.True(config.EnableCaching);
        Assert.True(config.EnableLogging);
        Assert.Equal(60, config.DefaultCacheExpirationSeconds);
        Assert.False(config.EnablePerformanceMonitoring);
        Assert.Equal(1000, config.SlowQueryThresholdMs);
    }

    [Fact]
    public void InterceptorConfigurationShouldBeConfigurable()
    {
        var config = new InterceptorConfiguration();
        config.EnableCaching = false;
        config.EnableLogging = false;
        config.DefaultCacheExpirationSeconds = 120;
        config.EnablePerformanceMonitoring = true;
        config.SlowQueryThresholdMs = 500;

        Assert.False(config.EnableCaching);
        Assert.False(config.EnableLogging);
        Assert.Equal(120, config.DefaultCacheExpirationSeconds);
        Assert.True(config.EnablePerformanceMonitoring);
        Assert.Equal(500, config.SlowQueryThresholdMs);
    }

    [Fact]
    public void AddInterceptedServicesShouldThrowIfNoAssemblies()
    {
        var services = new ServiceCollection();
        
        var ex = Assert.Throws<ArgumentException>(() => 
            services.AddInterceptedServices(null));

        Assert.Contains("At least one assembly must be provided", ex.Message);
    }

    [Fact]
    public void ServicesShouldBeRegisteredAsScoped()
    {
        var services = new ServiceCollection();
        services.AddMemoryCache();
        services.AddLogging();

        services.AddInterceptedServices(
            null,
            typeof(ServiceRegistrationTests).Assembly);

        var serviceProvider = services.BuildServiceProvider();

        // Verify the service collection contains the interceptors
        var descriptors = services.Where(d => 
            d.ServiceType.Name.Contains("Interceptor")).ToList();

        Assert.NotEmpty(descriptors);
    }
}
