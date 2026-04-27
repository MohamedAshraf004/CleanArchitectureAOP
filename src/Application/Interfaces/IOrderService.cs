namespace CleanArchitectureAOP.Application.Interfaces;

using CleanArchitectureAOP.Shared.Abstractions;
using CleanArchitectureAOP.Shared.Attributes;
using CleanArchitectureAOP.Application.DTOs;

/// <summary>
/// Service interface for order operations.
/// </summary>
public interface IOrderService : IInterceptedService
{
    //[Cached(ExpirationInSeconds = 300)]
    Task<OrderDto?> GetOrderByIdAsync(int id);

    [Cached(ExpirationInSeconds = 600)]
    Task<IEnumerable<OrderDto>> GetAllOrdersAsync();

    [Cached(ExpirationInSeconds = 600)]
    Task<IEnumerable<OrderDto>> GetOrdersByUserIdAsync(int userId);

    Task<OrderDto> CreateOrderAsync(CreateOrderDto createDto);

    Task<OrderDto> UpdateOrderStatusAsync(int id, int status);

    Task<bool> DeleteOrderAsync(int id);
}
