namespace CleanArchitectureAOP.Shared.Abstractions;

/// <summary>
/// Marker interface for services that should be intercepted.
/// All services implementing this interface will automatically have
/// caching and logging interceptors applied through Castle DynamicProxy.
/// </summary>
public interface IInterceptedService
{
}
