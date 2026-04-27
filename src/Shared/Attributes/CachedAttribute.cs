namespace CleanArchitectureAOP.Shared.Attributes;

/// <summary>
/// Attribute to mark methods that should be cached.
/// Can be applied to service methods to enable automatic caching with TTL.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class CachedAttribute : Attribute
{
    /// <summary>
    /// Cache expiration time in seconds. Default is 60 seconds.
    /// </summary>
    public int ExpirationInSeconds { get; set; } = 60;

    /// <summary>
    /// Whether to cache null results. Default is false.
    /// </summary>
    public bool CacheNullResults { get; set; } = false;

    public CachedAttribute() { }

    public CachedAttribute(int expirationInSeconds)
    {
        ExpirationInSeconds = expirationInSeconds;
    }
}
