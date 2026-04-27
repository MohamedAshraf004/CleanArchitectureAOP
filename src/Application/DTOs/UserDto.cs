namespace CleanArchitectureAOP.Application.DTOs;

public record UserDto(
    int Id,
    string Email,
    string FullName,
    bool IsActive);

public record CreateUserDto(
    string Email,
    string FullName);
