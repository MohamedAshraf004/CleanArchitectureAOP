namespace CleanArchitectureAOP.Application.Interfaces;

using CleanArchitectureAOP.Shared.Abstractions;
using CleanArchitectureAOP.Shared.Attributes;
using CleanArchitectureAOP.Application.DTOs;

/// <summary>
/// Service interface for product operations.
/// Implements IInterceptedService to enable automatic caching and logging.
/// </summary>
public interface IProductService : IInterceptedService
{
    [Cached(ExpirationInSeconds = 300)]
    Task<ProductDto?> GetProductByIdAsync(int id);

    [Cached(ExpirationInSeconds = 600)]
    Task<IEnumerable<ProductDto>> GetAllProductsAsync();

    Task<ProductDto> CreateProductAsync(CreateProductDto createDto);

    Task<ProductDto> UpdateProductAsync(int id, CreateProductDto updateDto);

    Task<bool> DeleteProductAsync(int id);

    [Cached(ExpirationInSeconds = 300)]
    Task<IEnumerable<ProductDto>> GetProductsByPriceRangeAsync(decimal minPrice, decimal maxPrice);
}
