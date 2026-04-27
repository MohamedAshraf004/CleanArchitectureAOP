namespace CleanArchitectureAOP.Shared.Interceptors;

using System.Collections.Concurrent;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Castle.DynamicProxy;
using CleanArchitectureAOP.Shared.Attributes;
using CleanArchitectureAOP.Shared.DependencyInjection;
using Microsoft.Extensions.Caching.Memory;

/// <summary>
/// Interceptor for caching async method results.
/// </summary>
public class CachingInterceptor : IInterceptor
{
    private readonly IMemoryCache _cache;
    private readonly InterceptorConfiguration _config;
    private static readonly ConcurrentDictionary<MethodInfo, CachedAttribute?> CachedMethodCache = new();

    public CachingInterceptor(IMemoryCache cache, InterceptorConfiguration config)
    {
        _cache = cache ?? throw new ArgumentNullException(nameof(cache));
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public void Intercept(IInvocation invocation)
    {
        if (!_config.EnableCaching)
        {
            invocation.Proceed();
            return;
        }

        var cacheAttribute = GetCachedAttribute(invocation.Method);
        if (cacheAttribute == null)
        {
            invocation.Proceed();
            return;
        }

        var cacheKey = GenerateCacheKey(invocation);
        var expirationSeconds = cacheAttribute.ExpirationInSeconds > 0 
            ? cacheAttribute.ExpirationInSeconds 
            : _config.DefaultCacheExpirationSeconds;

        var returnType = invocation.Method.ReturnType;

        // Check if return type is Task or Task<T>
        if (returnType == typeof(Task) || (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>)))
        {
            // For async methods, check cache first
            if (_cache.TryGetValue(cacheKey, out var cachedResult))
            {
                // Return cached result wrapped in a completed task
                if (returnType.IsGenericType)
                {
                    var resultType = returnType.GetGenericArguments()[0];
                    var taskType = typeof(Task).GetMethod(nameof(Task.FromResult), System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                    if (taskType != null)
                    {
                        var genericMethod = taskType.MakeGenericMethod(resultType);
                        invocation.ReturnValue = genericMethod.Invoke(null, new[] { cachedResult })!;
                        return;
                    }
                }
                else
                {
                    // Non-generic Task
                    invocation.ReturnValue = Task.CompletedTask;
                    return;
                }
            }

            // If not cached, proceed and wrap
            invocation.Proceed();

            var returnValue = invocation.ReturnValue;

            // Check if it's Task<T>
            if (returnType.IsGenericType && returnType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var resultType = returnType.GetGenericArguments()[0];
                var wrapperType = typeof(CachingInterceptor);
                
                var wrapMethod = wrapperType.GetMethod(
                    nameof(WrapCachedTaskAsync),
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                if (wrapMethod != null)
                {
                    var genericMethod = wrapMethod.MakeGenericMethod(resultType);
                    invocation.ReturnValue = genericMethod.Invoke(
                        this, 
                        new[] { returnValue, cacheKey, cacheAttribute, expirationSeconds })!;
                }
            }
            // Check if it's non-generic Task
            else if (returnType == typeof(Task))
            {
                invocation.ReturnValue = WrapPlainTaskAsync((Task)returnValue);
            }
        }
        else
        {
            // Synchronous method - not cached
            invocation.Proceed();
        }
    }

    /// <summary>
    /// Wraps a Task{T} to cache its result upon completion.
    /// </summary>
    private async Task<T> WrapCachedTaskAsync<T>(Task<T> task, string cacheKey, CachedAttribute attribute, int expirationSeconds)
    {
        var result = await task.ConfigureAwait(false);

        if (result != null || attribute.CacheNullResults)
        {
            var cacheOptions = new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(expirationSeconds)
            };

            _cache.Set(cacheKey, result, cacheOptions);
        }

        return result;
    }

    /// <summary>
    /// Wraps a non-generic Task.
    /// </summary>
    private static async Task WrapPlainTaskAsync(Task task)
    {
        await task.ConfigureAwait(false);
    }

    /// <summary>
    /// Generates a unique cache key based on method info and arguments.
    /// </summary>
    private static string GenerateCacheKey(IInvocation invocation)
    {
        var sb = new StringBuilder();
        sb.Append(invocation.TargetType.FullName);
        sb.Append("::");
        sb.Append(invocation.Method.Name);

        if (invocation.Arguments.Length > 0)
        {
            sb.Append("::");
            var argSignature = string.Join(",", 
                invocation.Arguments.Select((arg, i) => $"{invocation.Method.GetParameters()[i].ParameterType.Name}={SerializeArg(arg)}"));
            
            if (argSignature.Length > 256)
            {
                var hash = ComputeHash(argSignature);
                sb.Append(hash);
            }
            else
            {
                sb.Append(argSignature);
            }
        }

        return sb.ToString();
    }

    /// <summary>
    /// Serializes an argument for cache key generation.
    /// </summary>
    private static string SerializeArg(object? arg)
    {
        if (arg == null)
            return "null";

        if (arg is string str)
            return str;

        if (arg.GetType().IsPrimitive || arg is decimal or DateTime)
            return arg.ToString() ?? "null";

        try
        {
            return JsonSerializer.Serialize(arg);
        }
        catch
        {
            return arg.GetHashCode().ToString();
        }
    }

    /// <summary>
    /// Computes SHA256 hash of a string for key generation.
    /// </summary>
    private static string ComputeHash(string input)
    {
        using (var sha = SHA256.Create())
        {
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(input));
            return Convert.ToBase64String(hash).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        }
    }

    /// <summary>
    /// Gets the [Cached] attribute for a method.
    /// </summary>
    private static CachedAttribute? GetCachedAttribute(MethodInfo method)
    {
        return CachedMethodCache.GetOrAdd(method, m => m.GetCustomAttribute<CachedAttribute>());
    }
}
