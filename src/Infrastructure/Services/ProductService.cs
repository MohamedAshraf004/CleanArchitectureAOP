namespace CleanArchitectureAOP.Infrastructure.Services;

using CleanArchitectureAOP.Application.DTOs;
using CleanArchitectureAOP.Application.Interfaces;
using CleanArchitectureAOP.Shared.Abstractions;

/// <summary>
/// Implementation of IProductService with in-memory data storage for demonstration.
/// Implements IInterceptedService to enable automatic caching and logging via Castle DynamicProxy.
/// </summary>
public class ProductService : IProductService, IInterceptedService
{
    private static readonly List<ProductDto> Products = new()
    {
        new ProductDto(1, "Laptop", "High-performance laptop", 1299.99m, 10, DateTime.UtcNow),
        new ProductDto(2, "Mouse", "Wireless mouse", 29.99m, 50, DateTime.UtcNow),
        new ProductDto(3, "Keyboard", "Mechanical keyboard", 129.99m, 25, DateTime.UtcNow),
        new ProductDto(4, "Monitor", "4K UHD Monitor", 499.99m, 15, DateTime.UtcNow),
        new ProductDto(5, "USB-C Cable", "High-speed USB-C cable", 19.99m, 100, DateTime.UtcNow),
    };

    private static int _nextId = 6;

    public Task<ProductDto?> GetProductByIdAsync(int id)
    {
        // Simulate async operation
        var product = Products.FirstOrDefault(p => p.Id == id);
        return Task.FromResult(product);
    }

    public Task<IEnumerable<ProductDto>> GetAllProductsAsync()
    {
        return Task.FromResult(Products.AsEnumerable());
    }

    public Task<ProductDto> CreateProductAsync(CreateProductDto createDto)
    {
        var product = new ProductDto(
            _nextId++,
            createDto.Name,
            createDto.Description,
            createDto.Price,
            createDto.Stock,
            DateTime.UtcNow);

        Products.Add(product);
        return Task.FromResult(product);
    }

    public Task<ProductDto> UpdateProductAsync(int id, CreateProductDto updateDto)
    {
        var existing = Products.FirstOrDefault(p => p.Id == id);
        if (existing == null)
            throw new KeyNotFoundException($"Product with ID {id} not found");

        var updated = new ProductDto(
            id,
            updateDto.Name,
            updateDto.Description,
            updateDto.Price,
            updateDto.Stock,
            existing.CreatedAt);

        var index = Products.FindIndex(p => p.Id == id);
        Products[index] = updated;
        return Task.FromResult(updated);
    }

    public Task<bool> DeleteProductAsync(int id)
    {
        var product = Products.FirstOrDefault(p => p.Id == id);
        if (product == null)
            return Task.FromResult(false);

        Products.Remove(product);
        return Task.FromResult(true);
    }

    public Task<IEnumerable<ProductDto>> GetProductsByPriceRangeAsync(decimal minPrice, decimal maxPrice)
    {
        var filtered = Products.Where(p => p.Price >= minPrice && p.Price <= maxPrice);
        return Task.FromResult(filtered);
    }
}

