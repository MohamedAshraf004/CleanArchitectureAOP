namespace CleanArchitectureAOP.Infrastructure.Services;

using CleanArchitectureAOP.Application.DTOs;
using CleanArchitectureAOP.Application.Interfaces;
using CleanArchitectureAOP.Shared.Abstractions;

/// <summary>
/// Implementation of IUserService with in-memory data storage.
/// Implements IInterceptedService to enable automatic caching and logging.
/// </summary>
public class UserService : IUserService, IInterceptedService
{
    private static readonly List<UserDto> Users = new()
    {
        new UserDto(1, "john@example.com", "John Doe", true),
        new UserDto(2, "jane@example.com", "Jane Smith", true),
        new UserDto(3, "bob@example.com", "Bob Johnson", true),
    };

    private static int _nextId = 4;

    public Task<UserDto?> GetUserByIdAsync(int id)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        return Task.FromResult(user);
    }

    public Task<IEnumerable<UserDto>> GetAllUsersAsync()
    {
        return Task.FromResult(Users.AsEnumerable());
    }

    public Task<UserDto> CreateUserAsync(CreateUserDto createDto)
    {
        var user = new UserDto(_nextId++, createDto.Email, createDto.FullName, true);
        Users.Add(user);
        return Task.FromResult(user);
    }

    public Task<UserDto> UpdateUserAsync(int id, CreateUserDto updateDto)
    {
        var existing = Users.FirstOrDefault(u => u.Id == id);
        if (existing == null)
            throw new KeyNotFoundException($"User with ID {id} not found");

        var updated = new UserDto(id, updateDto.Email, updateDto.FullName, existing.IsActive);
        var index = Users.FindIndex(u => u.Id == id);
        Users[index] = updated;
        return Task.FromResult(updated);
    }

    public Task<bool> DeleteUserAsync(int id)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        if (user == null)
            return Task.FromResult(false);

        Users.Remove(user);
        return Task.FromResult(true);
    }
}

