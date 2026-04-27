namespace CleanArchitectureAOP.Application.DTOs;

public record OrderDto(
    int Id,
    int UserId,
    decimal TotalAmount,
    int Status,
    DateTime OrderDate);

public record CreateOrderDto(
    int UserId,
    decimal TotalAmount);
