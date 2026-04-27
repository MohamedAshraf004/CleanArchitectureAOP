using CleanArchitectureAOP.Shared.DependencyInjection;
using CleanArchitectureAOP.Infrastructure.Services;
using Microsoft.Extensions.Caching.Memory;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container
builder.Services.AddControllers();

// Add memory cache (required for caching interceptor)
builder.Services.AddMemoryCache();

// Add logging
builder.Services.AddLogging();

// Register intercepted services with automatic proxy decoration
// This scans for all classes implementing IInterceptedService and wraps them with Castle DynamicProxy
// Interceptors are applied in order: LoggingInterceptor → CachingInterceptor → Service
builder.Services.AddInterceptedServices(
    config =>
    {
        config.EnableCaching = true;
        config.EnableLogging = true;
        config.DefaultCacheExpirationSeconds = 60;
        config.EnablePerformanceMonitoring = true;
        config.SlowQueryThresholdMs = 500;
    },
    typeof(ProductService).Assembly);

// Add Swagger for API documentation
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
//builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline
if (app.Environment.IsDevelopment())
{
    //app.MapOpenApi(); // endpoint: /openapi/v1.json

    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "Clean Architecture AOP API v1");
    });
}

app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

app.Run();

