# Clean Architecture AOP API - Production-Grade ASP.NET Core Web API

A comprehensive, production-ready ASP.NET Core Web API demonstrating **Clean Architecture**, **Automatic Service Registration**, and **Aspect-Oriented Programming (AOP)** with interceptors for **caching** and **logging**.

## 🎯 Project Overview

This solution implements a complete enterprise-grade API that showcases:

- ✅ **Clean Architecture** - Strict separation of concerns across 5 layers
- ✅ **Automatic Service Registration** - Zero manual registration via Scrutor
- ✅ **Castle DynamicProxy** - Transparent proxy-based interception
- ✅ **Cross-Cutting Concerns** - Caching and Logging applied automatically
- ✅ **Attribute-Based Configuration** - `[Cached]` attribute for fine-grained control
- ✅ **Thread-Safe** - Concurrent dictionary caching, async-safe operations
- ✅ **Performance Monitoring** - Slow query detection and logging
- ✅ **SOLID Principles** - Dependency inversion, interface segregation, etc.
- ✅ **Unit Tests** - Comprehensive xUnit tests validating the system

## 📦 Project Structure

```
solution/
├── src/
│   ├── Api/                              # ASP.NET Core Web API
│   │   ├── Controllers/
│   │   │   ├── ProductsController.cs
│   │   │   ├── UsersController.cs
│   │   │   └── OrdersController.cs
│   │   ├── Program.cs                    # DI configuration
│   │   └── CleanArchitectureAOP.Api.csproj
│   │
│   ├── Application/                      # Use Cases & DTOs
│   │   ├── Interfaces/
│   │   │   ├── IProductService.cs        # Decorated with [Cached]
│   │   │   ├── IUserService.cs
│   │   │   └── IOrderService.cs
│   │   ├── DTOs/
│   │   │   ├── ProductDto.cs
│   │   │   ├── UserDto.cs
│   │   │   └── OrderDto.cs
│   │   └── CleanArchitectureAOP.Application.csproj
│   │
│   ├── Infrastructure/                   # Implementations & Data Access
│   │   ├── Services/
│   │   │   ├── ProductService.cs         # Implements IInterceptedService
│   │   │   ├── UserService.cs
│   │   │   └── OrderService.cs
│   │   └── CleanArchitectureAOP.Infrastructure.csproj
│   │
│   ├── Domain/                           # Business Logic & Entities
│   │   └── CleanArchitectureAOP.Domain.csproj
│   │
│   └── Shared/                           # Cross-Cutting Concerns
│       ├── Abstractions/
│       │   └── IInterceptedService.cs    # Marker interface for interception
│       ├── Attributes/
│       │   └── CachedAttribute.cs        # Mark methods for caching
│       ├── DependencyInjection/
│       │   ├── InterceptorConfiguration.cs
│       │   └── ServiceCollectionExtensions.cs
│       ├── Interceptors/
│       │   ├── CachingInterceptor.cs     # IMemoryCache wrapper
│       │   └── LoggingInterceptor.cs     # Execution time & args logging
│       └── CleanArchitectureAOP.Shared.csproj
│
└── tests/                                # Unit Tests
    ├── InterceptorIntegrationTests.cs    # Integration tests for proxies
    ├── ServiceRegistrationTests.cs        # DI & Scrutor tests
    └── CleanArchitectureAOP.Tests.csproj
```

## 🏗️ Architecture Layers

### 1. **Domain Layer**
Contains pure business logic and domain entities (currently minimal for this demo).

### 2. **Application Layer**
- **Interfaces** - Service contracts (e.g., `IProductService`)
- **DTOs** - Data Transfer Objects for API responses
- All service interfaces inherit from `IInterceptedService`
- Methods marked with `[Cached(ExpirationInSeconds = X)]` for caching

### 3. **Infrastructure Layer**
- **Service Implementations** - Classes implementing application interfaces
- All services must implement `IInterceptedService` to enable interception
- In-memory data storage for demo (easily swappable with EF Core, Dapper, etc.)

### 4. **Shared Layer**
- **Interceptors** - Castle DynamicProxy interceptor implementations
- **Abstractions** - Marker interfaces and cross-cutting contracts
- **Attributes** - Custom attributes like `[Cached]`
- **DependencyInjection** - Service collection extension methods

### 5. **API Layer**
- **Controllers** - ASP.NET Core REST endpoints
- Simple dependency injection - no knowledge of proxies or caching
- Controllers work with services transparently

## 🔄 How It Works

### Service Registration & Proxying

```csharp
// In Program.cs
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
```

**Flow:**
1. **Scan** - Scrutor scans `Infrastructure` assembly for `IInterceptedService` implementations
2. **Register** - Each implementation is registered as scoped
3. **Proxy** - Each service is wrapped with Castle DynamicProxy
4. **Intercept** - Interceptors (Logging → Caching) are applied

### Caching Interceptor

```
Request → LoggingInterceptor → CachingInterceptor → Service
                    ↓                   ↓
            Log method entry      Check cache (hit/miss)
            Measure time          Cache result on completion
            Log exceptions        Return cached on next call
```

**Features:**
- ✅ Async-safe (handles `Task` and `Task<T>`)
- ✅ Attribute-controlled (`[Cached(ExpirationInSeconds = 300)]`)
- ✅ Smart key generation (service name + method name + arguments hash)
- ✅ Configurable TTL per method or globally
- ✅ Null value caching control
- ✅ Thread-safe with `ConcurrentDictionary`

### Logging Interceptor

```
Request → LoggingInterceptor → CachingInterceptor → Service
                ↓                           ↓
            [DEBUG] Calling Service.Method with args: (...)
            [DEBUG] Completed Service.Method in 45ms
            [WARN] Slow method execution: Service.Method took 1250ms (threshold: 500ms)
            [ERROR] Exception in Service.Method: ...
```

**Features:**
- ✅ Logs method entry and exit
- ✅ Measures execution time (sync and async)
- ✅ Detects slow queries (configurable threshold)
- ✅ Safely formats arguments (max 1000 chars)
- ✅ Logs exceptions with stack traces

## 📋 Configuration

### InterceptorConfiguration

```csharp
public class InterceptorConfiguration
{
    public bool EnableCaching { get; set; } = true;
    public bool EnableLogging { get; set; } = true;
    public int DefaultCacheExpirationSeconds { get; set; } = 60;
    public bool EnablePerformanceMonitoring { get; set; } = false;
    public long SlowQueryThresholdMs { get; set; } = 1000;
}
```

### Example: Disabling Caching for Write Operations

The `ProductService.CreateProductAsync()` method is NOT marked with `[Cached]`, so it bypasses caching:

```csharp
public interface IProductService : IInterceptedService
{
    [Cached(ExpirationInSeconds = 300)]
    Task<ProductDto?> GetProductByIdAsync(int id);  // Cached
    
    // No [Cached] attribute - not cached
    Task<ProductDto> CreateProductAsync(CreateProductDto createDto);
}
```

## 🚀 Getting Started

### Prerequisites
- .NET 10
- Visual Studio 2026 or higher (or VS Code with C# extension)

### Running the API

```bash
# Navigate to API project
cd src/Api

# Run the API
dotnet run

# API will be available at https://localhost:7001
```

### Running Tests

```bash
cd tests

# Run all tests
dotnet test

# Run specific test class
dotnet test --filter CleanArchitectureAOP.Tests.InterceptorIntegrationTests

# Run with verbose output
dotnet test --verbosity detailed
```

### API Endpoints

#### Products
```
GET    /api/products              # Get all products (cached 600s)
GET    /api/products/{id}         # Get product by ID (cached 300s)
POST   /api/products              # Create product (not cached)
PUT    /api/products/{id}         # Update product (not cached)
DELETE /api/products/{id}         # Delete product (not cached)
```

#### Users
```
GET    /api/users                 # Get all users (cached 600s)
GET    /api/users/{id}            # Get user by ID (cached 300s)
POST   /api/users                 # Create user (not cached)
PUT    /api/users/{id}            # Update user (not cached)
DELETE /api/users/{id}            # Delete user (not cached)
```

#### Orders
```
GET    /api/orders                # Get all orders (cached 600s)
GET    /api/orders/{id}           # Get order by ID (cached 300s)
GET    /api/orders/user/{userId}  # Get orders by user (cached 600s)
POST   /api/orders                # Create order (not cached)
PUT    /api/orders/{id}/status    # Update order status (not cached)
DELETE /api/orders/{id}           # Delete order (not cached)
```

### Example Request

```bash
# Get all products (first call - executes service)
curl https://localhost:7001/api/products

# Get all products again (second call - from cache)
curl https://localhost:7001/api/products

# Logs will show:
# [DEBUG] Calling ProductService.GetAllProductsAsync with arguments: (no arguments)
# [DEBUG] Completed ProductService.GetAllProductsAsync in 12ms
# [DEBUG] Calling ProductService.GetAllProductsAsync with arguments: (no arguments)
# [DEBUG] Completed ProductService.GetAllProductsAsync in 0ms  <- From cache!
```

## 🧪 Test Coverage

All 14 tests pass:

### InterceptorIntegrationTests
- ✅ `ServiceShouldBeProxy` - Verifies Castle proxy wrapping
- ✅ `CachingShouldCacheResults` - Cache hit/miss verification
- ✅ `CachingWithDifferentArgumentsShouldNotReturnCachedResult` - Cache key uniqueness
- ✅ `MultipleServicesCanBeIntercepted` - Multiple service interception
- ✅ `GetAllProductsShouldBeCached` - Collection caching
- ✅ `WriteOperationsShouldNotBeCached` - No-cache for mutations
- ✅ `ServiceShouldBeScoped` - Scoped lifetime verification
- ✅ `InterfaceImplementationShouldBePreserved` - Proxy interface conformance
- ✅ `CacheShouldRespectExpirationTime` - TTL verification
- ✅ `AsyncOperationsShouldComplete` - Async method handling

### ServiceRegistrationTests
- ✅ `InterceptorConfigurationShouldHaveDefaultValues` - Default config
- ✅ `InterceptorConfigurationShouldBeConfigurable` - Config customization
- ✅ `AddInterceptedServicesShouldThrowIfNoAssemblies` - Input validation
- ✅ `ServicesShouldBeRegisteredAsScoped` - Lifetime verification

## 🔒 SOLID Principles Applied

| Principle | Implementation |
|-----------|-----------------|
| **S**ingle Responsibility | Each interceptor has one job (Caching XOR Logging) |
| **O**pen/Closed | Easy to add new interceptors without modifying existing code |
| **L**iskov Substitution | Proxies maintain interface contracts of wrapped services |
| **I**nterface Segregation | Small, focused interfaces (`IInterceptedService`, `IProductService`) |
| **D**ependency Inversion | Controllers depend on abstractions, not implementations |

## ⚡ Performance Considerations

1. **Efficient Caching Keys**
   - Uses SHA256 hashing for complex argument signatures
   - Cache keys are limited to ~256 characters
   - Concurrent dictionary prevents lock contention

2. **Async/Await Best Practices**
   - All interceptors properly handle `Task` and `Task<T>`
   - Uses `ConfigureAwait(false)` to avoid context switching
   - No blocking calls in async code paths

3. **Reflection Caching**
   - `CachedMethodCache` stores `[Cached]` attribute lookups
   - Avoids repeated reflection on hot paths
   - Uses `ConcurrentDictionary` for thread-safety

4. **Lazy Wrapping**
   - Interceptors only wrap tasks when necessary
   - Synchronous methods bypass async wrapping

## 📚 NuGet Packages

| Package | Version | Purpose |
|---------|---------|---------|
| **Castle.Core** | 5.1.1 | DynamicProxy interception engine |
| **Scrutor** | 4.2.2 | Automatic assembly scanning & registration |
| **Microsoft.Extensions.Caching.Memory** | 10.0.0 | In-process caching |
| **Microsoft.Extensions.DependencyInjection** | 10.0.0 | Built-in DI container |
| **Microsoft.Extensions.Logging** | 10.0.0 | Structured logging |
| **Swashbuckle.AspNetCore** | 7.3.1 | Swagger/OpenAPI documentation |
| **xunit** | 2.9.3 | Unit testing framework |

## 🎁 Bonus Features

### Custom Attributes
```csharp
[Cached(ExpirationInSeconds = 600, CacheNullResults = false)]
Task<UserDto?> GetUserByIdAsync(int id);
```

### Performance Monitoring
```csharp
config.EnablePerformanceMonitoring = true;
config.SlowQueryThresholdMs = 500;  // Logs warnings for queries > 500ms
```

### Configurable Interceptors
```csharp
config.EnableCaching = true;   // Toggle caching on/off globally
config.EnableLogging = true;   // Toggle logging on/off globally
```

## 🚀 Production Readiness

### ✅ Implemented
- Comprehensive error handling
- Null safety throughout
- Thread-safe concurrent collections
- Proper async/await patterns
- Attribute-based feature flags
- Configurable performance thresholds
- Extensive unit tests

### 🔮 Future Enhancements
- Redis caching backend (implementation-agnostic interface ready)
- Distributed caching support
- Custom interceptor chaining strategies
- Performance metrics collection (APM integration)
- Request correlation IDs for tracing
- Circuit breaker pattern for resilience

## 📝 Code Examples

### Creating a New Intercepted Service

```csharp
// 1. Define interface (Application layer)
public interface INotificationService : IInterceptedService
{
    [Cached(ExpirationInSeconds = 300)]
    Task<IEnumerable<NotificationDto>> GetUnreadAsync(int userId);
    
    Task SendAsync(CreateNotificationDto dto);
}

// 2. Implement class (Infrastructure layer)
public class NotificationService : INotificationService, IInterceptedService
{
    public async Task<IEnumerable<NotificationDto>> GetUnreadAsync(int userId)
    {
        // Service implementation - caching & logging handled automatically
    }
    
    public async Task SendAsync(CreateNotificationDto dto)
    {
        // No [Cached] attribute, so not cached
    }
}

// 3. Register in Program.cs (already automatic via Scrutor!)
// Just call AddInterceptedServices and it scans the assembly

// 4. Inject into controller
public class NotificationsController : ControllerBase
{
    private readonly INotificationService _service;
    
    public NotificationsController(INotificationService service)
    {
        _service = service;
    }
    
    [HttpGet("unread")]
    public async Task<IActionResult> GetUnread(int userId)
    {
        var notifications = await _service.GetUnreadAsync(userId);
        return Ok(notifications);
    }
}
```

## 🤝 Contributing

This is an educational/reference implementation. Adapt as needed for your requirements!

## 📄 License

Educational Use - Feel free to use as a reference for learning Clean Architecture and AOP patterns.

---

**Built with .NET 10** | **Production-Grade Architecture** | **Fully Tested**
