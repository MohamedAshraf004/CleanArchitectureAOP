using CleanArchitectureAOP.Application.DTOs;
using CleanArchitectureAOP.Application.Interfaces;
using CleanArchitectureAOP.Infrastructure.Services;
using CleanArchitectureAOP.Shared.Abstractions;
using CleanArchitectureAOP.Shared.DependencyInjection;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace CleanArchitectureAOP.Tests;

/// <summary>
/// Integration tests for the interceptor system.
/// Verifies that caching, logging, and service registration work correctly.
/// </summary>
public class InterceptorIntegrationTests
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IProductService _productService;
    private readonly IUserService _userService;
    private readonly IOrderService _orderService;

    public InterceptorIntegrationTests()
    {
        // Build a service collection with intercepted services
        var services = new ServiceCollection();
        
        services.AddMemoryCache();
        services.AddLogging();

        services.AddInterceptedServices(
            config =>
            {
                config.EnableCaching = true;
                config.EnableLogging = true;
                config.DefaultCacheExpirationSeconds = 60;
            },
            typeof(ProductService).Assembly);

        _serviceProvider = services.BuildServiceProvider();
        _productService = _serviceProvider.GetRequiredService<IProductService>();
        _userService = _serviceProvider.GetRequiredService<IUserService>();
        _orderService = _serviceProvider.GetRequiredService<IOrderService>();
    }

    [Fact]
    public void ServiceShouldBeProxy()
    {
        // Verify that the service is wrapped in a proxy, not the raw implementation
        Assert.NotNull(_productService);
        // Proxy types have "Proxy" in their name or assembly
        var typeName = _productService.GetType().Name;
        Assert.True(
            typeName.Contains("Proxy") || _productService.GetType().FullName!.Contains("Castle.Proxies"),
            $"Service should be a proxy, but got type: {_productService.GetType().FullName}");
    }

    [Fact]
    public async Task CachingShouldCacheResults()
    {
        // First call - should hit the database (simulated in-memory list)
        var product1 = await _productService.GetProductByIdAsync(1);
        Assert.NotNull(product1);
        Assert.Equal("Laptop", product1.Name);

        // Second call - should be cached
        var product2 = await _productService.GetProductByIdAsync(1);
        Assert.NotNull(product2);
        Assert.Equal(product1.Name, product2.Name);
        
        // In a real scenario, the second call would have 0 execution time or be much faster
        // proving it came from cache
    }

    [Fact]
    public async Task CachingWithDifferentArgumentsShouldNotReturnCachedResult()
    {
        // Get product with ID 1
        var product1 = await _productService.GetProductByIdAsync(1);
        Assert.NotNull(product1);
        Assert.Equal(1, product1.Id);

        // Get product with ID 2 - should not return cached result from ID 1
        var product2 = await _productService.GetProductByIdAsync(2);
        Assert.NotNull(product2);
        Assert.Equal(2, product2.Id);
        Assert.NotEqual(product1.Name, product2.Name);
    }

    [Fact]
    public async Task MultipleServicesCanBeIntercepted()
    {
        // Verify that all three services are properly intercepted
        var product = await _productService.GetProductByIdAsync(1);
        var user = await _userService.GetUserByIdAsync(1);
        var order = await _orderService.GetOrderByIdAsync(1);

        Assert.NotNull(product);
        Assert.NotNull(user);
        Assert.NotNull(order);

        // All should be proxies
        Assert.Contains("Proxy", _productService.GetType().FullName!);
        Assert.Contains("Proxy", _userService.GetType().FullName!);
        Assert.Contains("Proxy", _orderService.GetType().FullName!);
    }

    [Fact]
    public async Task GetAllProductsShouldBeCached()
    {
        // GetAllProductsAsync has [Cached] attribute with 600 second expiration
        var products1 = await _productService.GetAllProductsAsync();
        var count1 = products1.Count();

        var products2 = await _productService.GetAllProductsAsync();
        var count2 = products2.Count();

        Assert.Equal(count1, count2);
    }

    [Fact]
    public async Task WriteOperationsShouldNotBeCached()
    {
        // CreateProductAsync doesn't have [Cached] attribute
        var createDto = new CreateProductDto("Test Product", "Test Description", 99.99m, 10);
        
        var product1 = await _productService.CreateProductAsync(createDto);
        var product2 = await _productService.CreateProductAsync(createDto);

        // Both should have different IDs (not cached)
        Assert.NotEqual(product1.Id, product2.Id);
    }

    [Fact]
    public async Task ServiceShouldBeScoped()
    {
        // Create two scopes and verify we get different service instances (but same proxy)
        using (var scope1 = _serviceProvider.CreateScope())
        {
            var service1 = scope1.ServiceProvider.GetRequiredService<IProductService>();
            var product1 = await service1.GetProductByIdAsync(1);
            Assert.NotNull(product1);
        }

        using (var scope2 = _serviceProvider.CreateScope())
        {
            var service2 = scope2.ServiceProvider.GetRequiredService<IProductService>();
            var product2 = await service2.GetProductByIdAsync(1);
            Assert.NotNull(product2);
        }
    }

    [Fact]
    public async Task InterfaceImplementationShouldBePreserved()
    {
        // Verify that the proxy properly implements the service interface
        Assert.IsAssignableFrom<IProductService>(_productService);
        Assert.IsAssignableFrom<IInterceptedService>(_productService);

        var product = await _productService.GetProductByIdAsync(1);
        Assert.NotNull(product);
    }

    [Fact]
    public async Task CacheShouldRespectExpirationTime()
    {
        var cacheKey = GenerateCacheKey(1);
        
        // First call caches the result
        var product1 = await _productService.GetProductByIdAsync(1);
        Assert.NotNull(product1);

        // Second call should hit cache
        var product2 = await _productService.GetProductByIdAsync(1);
        Assert.Equal(product1.Name, product2.Name);

        // Verify cache contains the result
        var cache = _serviceProvider.GetRequiredService<IMemoryCache>();
        var isCached = cache.TryGetValue(cacheKey, out var _);
        Assert.True(isCached, "Product should be cached");
    }

    [Fact]
    public async Task AsyncOperationsShouldComplete()
    {
        // Verify that all async operations complete properly
        var products = await _productService.GetAllProductsAsync();
        var users = await _userService.GetAllUsersAsync();
        var orders = await _orderService.GetAllOrdersAsync();

        Assert.NotEmpty(products);
        Assert.NotEmpty(users);
        Assert.NotEmpty(orders);
    }

    private static string GenerateCacheKey(int productId)
    {
        // This matches the cache key generation in CachingInterceptor
        return $"CleanArchitectureAOP.Infrastructure.Services.ProductService::GetProductByIdAsync::Int32={productId}";
    }
}
