namespace CleanArchitectureAOP.Shared.DependencyInjection;

/// <summary>
/// Configuration for interceptors applied to services.
/// Allows enabling/disabling specific cross-cutting concerns.
/// </summary>
public class InterceptorConfiguration
{
    /// <summary>
    /// Enable caching interceptor for methods marked with [Cached] attribute.
    /// </summary>
    public bool EnableCaching { get; set; } = true;

    /// <summary>
    /// Enable logging interceptor to log method calls and execution times.
    /// </summary>
    public bool EnableLogging { get; set; } = true;

    /// <summary>
    /// Default cache expiration time in seconds when not specified on method.
    /// </summary>
    public int DefaultCacheExpirationSeconds { get; set; } = 60;

    /// <summary>
    /// Enable performance monitoring and slow query detection.
    /// </summary>
    public bool EnablePerformanceMonitoring { get; set; } = false;

    /// <summary>
    /// Threshold in milliseconds to consider a method call as "slow".
    /// </summary>
    public long SlowQueryThresholdMs { get; set; } = 1000;
}
