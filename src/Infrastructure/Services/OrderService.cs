namespace CleanArchitectureAOP.Infrastructure.Services;

using CleanArchitectureAOP.Application.DTOs;
using CleanArchitectureAOP.Application.Interfaces;
using CleanArchitectureAOP.Shared.Abstractions;

/// <summary>
/// Implementation of IOrderService with in-memory data storage.
/// Implements IInterceptedService to enable automatic caching and logging.
/// </summary>
public class OrderService : IOrderService, IInterceptedService
{
    private static readonly List<OrderDto> Orders = new()
    {
        new OrderDto(1, 1, 1329.98m, 0, DateTime.UtcNow.AddDays(-5)),
        new OrderDto(2, 2, 159.97m, 2, DateTime.UtcNow.AddDays(-3)),
        new OrderDto(3, 1, 49.98m, 1, DateTime.UtcNow.AddDays(-1)),
    };

    private static int _nextId = 4;

    public Task<OrderDto?> GetOrderByIdAsync(int id)
    {
        var order = Orders.FirstOrDefault(o => o.Id == id);
        return Task.FromResult(order);
    }

    public Task<IEnumerable<OrderDto>> GetAllOrdersAsync()
    {
        return Task.FromResult(Orders.AsEnumerable());
    }

    public Task<IEnumerable<OrderDto>> GetOrdersByUserIdAsync(int userId)
    {
        var filtered = Orders.Where(o => o.UserId == userId);
        return Task.FromResult(filtered);
    }

    public Task<OrderDto> CreateOrderAsync(CreateOrderDto createDto)
    {
        var order = new OrderDto(_nextId++, createDto.UserId, createDto.TotalAmount, 0, DateTime.UtcNow);
        Orders.Add(order);
        return Task.FromResult(order);
    }

    public Task<OrderDto> UpdateOrderStatusAsync(int id, int status)
    {
        var existing = Orders.FirstOrDefault(o => o.Id == id);
        if (existing == null)
            throw new KeyNotFoundException($"Order with ID {id} not found");

        var updated = new OrderDto(id, existing.UserId, existing.TotalAmount, status, existing.OrderDate);
        var index = Orders.FindIndex(o => o.Id == id);
        Orders[index] = updated;
        return Task.FromResult(updated);
    }

    public Task<bool> DeleteOrderAsync(int id)
    {
        var order = Orders.FirstOrDefault(o => o.Id == id);
        if (order == null)
            return Task.FromResult(false);

        Orders.Remove(order);
        return Task.FromResult(true);
    }
}

