namespace CleanArchitectureAOP.Shared.Interceptors;

using System.Diagnostics;
using System.Text;
using Castle.DynamicProxy;
using CleanArchitectureAOP.Shared.DependencyInjection;
using Microsoft.Extensions.Logging;

/// <summary>
/// Interceptor for logging method calls, execution times, and arguments.
/// </summary>
public class LoggingInterceptor : IInterceptor
{
    private readonly ILogger<LoggingInterceptor> _logger;
    private readonly InterceptorConfiguration _config;
    private const int MaxArgumentLength = 1000;

    public LoggingInterceptor(ILogger<LoggingInterceptor> logger, InterceptorConfiguration config)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public void Intercept(IInvocation invocation)
    {
        if (!_config.EnableLogging)
        {
            invocation.Proceed();
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var methodName = GetMethodName(invocation);
        var argumentsInfo = FormatArguments(invocation.Arguments);

        try
        {
            _logger.LogDebug(
                "Calling {MethodName} with arguments: {Arguments}",
                methodName,
                argumentsInfo);

            invocation.Proceed();

            var returnValue = invocation.ReturnValue;

            // Handle async methods
            if (returnValue is Task task)
            {
                if (returnValue.GetType().IsGenericType)
                {
                    var resultType = returnValue.GetType().GetGenericArguments()[0];
                    var wrapperType = typeof(LoggingInterceptor);
                    
                    var wrapMethod = wrapperType.GetMethod(
                        nameof(WrapLoggedTaskAsync),
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

                    if (wrapMethod != null)
                    {
                        var genericMethod = wrapMethod.MakeGenericMethod(resultType);
                        invocation.ReturnValue = genericMethod.Invoke(this, new[] { returnValue, methodName, stopwatch })!;
                    }
                }
                else
                {
                    invocation.ReturnValue = WrapPlainTaskAsync(task, methodName, stopwatch);
                }
            }
            else
            {
                stopwatch.Stop();
                LogExecutionTime(methodName, stopwatch.ElapsedMilliseconds);
            }
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "Exception in {MethodName} after {ExecutionTime}ms",
                methodName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
    }

    /// <summary>
    /// Wraps a generic Task{T} to log its completion.
    /// </summary>
    private async Task<T> WrapLoggedTaskAsync<T>(Task<T> task, string methodName, Stopwatch stopwatch)
    {
        try
        {
            var result = await task.ConfigureAwait(false);
            stopwatch.Stop();
            LogExecutionTime(methodName, stopwatch.ElapsedMilliseconds);
            return result;
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "Exception in async {MethodName} after {ExecutionTime}ms",
                methodName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
    }

    /// <summary>
    /// Wraps a non-generic Task to log its completion.
    /// </summary>
    private async Task WrapPlainTaskAsync(Task task, string methodName, Stopwatch stopwatch)
    {
        try
        {
            await task.ConfigureAwait(false);
            stopwatch.Stop();
            LogExecutionTime(methodName, stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "Exception in async {MethodName} after {ExecutionTime}ms",
                methodName,
                stopwatch.ElapsedMilliseconds);

            throw;
        }
    }

    /// <summary>
    /// Logs execution time with appropriate level based on configured threshold.
    /// </summary>
    private void LogExecutionTime(string methodName, long executionTimeMs)
    {
        if (_config.EnablePerformanceMonitoring && executionTimeMs > _config.SlowQueryThresholdMs)
        {
            _logger.LogWarning(
                "Slow method execution: {MethodName} took {ExecutionTime}ms (threshold: {Threshold}ms)",
                methodName,
                executionTimeMs,
                _config.SlowQueryThresholdMs);
        }
        else
        {
            _logger.LogDebug(
                "Completed {MethodName} in {ExecutionTime}ms",
                methodName,
                executionTimeMs);
        }
    }

    /// <summary>
    /// Formats method name as ClassName.MethodName.
    /// </summary>
    private static string GetMethodName(IInvocation invocation)
    {
        return $"{invocation.TargetType.Name}.{invocation.Method.Name}";
    }

    /// <summary>
    /// Safely formats method arguments for logging.
    /// </summary>
    private static string FormatArguments(object?[] arguments)
    {
        if (arguments.Length == 0)
            return "(no arguments)";

        var sb = new StringBuilder();
        sb.Append("(");

        for (int i = 0; i < arguments.Length; i++)
        {
            if (i > 0)
                sb.Append(", ");

            var arg = arguments[i];
            var argString = arg?.ToString() ?? "null";

            if (argString.Length > MaxArgumentLength)
                argString = argString.Substring(0, MaxArgumentLength) + "...";

            sb.Append(argString);
        }

        sb.Append(")");
        return sb.ToString();
    }
}
