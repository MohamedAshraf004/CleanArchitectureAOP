namespace CleanArchitectureAOP.Application.Interfaces;

using CleanArchitectureAOP.Shared.Abstractions;
using CleanArchitectureAOP.Shared.Attributes;
using CleanArchitectureAOP.Application.DTOs;

/// <summary>
/// Service interface for user operations.
/// </summary>
public interface IUserService : IInterceptedService
{
    [Cached(ExpirationInSeconds = 300)]
    Task<UserDto?> GetUserByIdAsync(int id);

    [Cached(ExpirationInSeconds = 600)]
    Task<IEnumerable<UserDto>> GetAllUsersAsync();

    Task<UserDto> CreateUserAsync(CreateUserDto createDto);

    Task<UserDto> UpdateUserAsync(int id, CreateUserDto updateDto);

    Task<bool> DeleteUserAsync(int id);
}
