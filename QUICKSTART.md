## 🚀 QUICK START GUIDE

### Prerequisites
- .NET 10 SDK installed
- Visual Studio 2026 or VS Code with C# extension
- Postman or similar API testing tool (optional)

---

## Running the Application

### 1. Build the Solution
```bash
dotnet build
```

### 2. Run the API
```bash
cd src/Api
dotnet run
```

**Expected Output:**
```
info: Microsoft.Hosting.Lifetime[14]
      Now listening on: https://localhost:7001
```

### 3. Test an Endpoint

**First call (executes service, caches result):**
```bash
curl https://localhost:7001/api/products/1
```

**Output:**
```json
{
  "id": 1,
  "name": "Laptop",
  "description": "High-performance laptop",
  "price": 1299.99,
  "stock": 10,
  "createdAt": "2024-01-15T10:30:00Z"
}
```

**Second call (returns cached result instantly):**
```bash
curl https://localhost:7001/api/products/1
```

Same response, but from cache!

---

## Running Tests

### Run All Tests
```bash
cd tests
dotnet test
```

### Expected Output:
```
Test run completed. Ran 14 test(s). 14 Passed, 0 Failed
```

---

## Observing the Interceptors in Action

### Enable Logging to Console

Edit `src/Api/Program.cs`:
```csharp
builder.Services.AddLogging(config =>
{
    config.AddConsole();  // Add this line
    config.SetMinimumLevel(LogLevel.Debug);
});
```

### Then make requests:

**First Request** (logs method call and execution time):
```
[DBG] Calling ProductService.GetProductByIdAsync with arguments: (1)
[DBG] Completed ProductService.GetProductByIdAsync in 12ms
```

**Second Request** (returns from cache, much faster):
```
[DBG] Calling ProductService.GetProductByIdAsync with arguments: (1)
[DBG] Completed ProductService.GetProductByIdAsync in 0ms
```

**Slow Query** (if exceeds 500ms threshold):
```
[WRN] Slow method execution: ProductService.GetProductByIdAsync took 1250ms (threshold: 500ms)
```

---

## Key API Endpoints

### Products
| Method | Endpoint | Cached | TTL |
|--------|----------|--------|-----|
| GET | `/api/products` | ✅ | 600s |
| GET | `/api/products/{id}` | ✅ | 300s |
| POST | `/api/products` | ❌ | - |
| PUT | `/api/products/{id}` | ❌ | - |
| DELETE | `/api/products/{id}` | ❌ | - |

### Users
| Method | Endpoint | Cached | TTL |
|--------|----------|--------|-----|
| GET | `/api/users` | ✅ | 600s |
| GET | `/api/users/{id}` | ✅ | 300s |
| POST | `/api/users` | ❌ | - |
| PUT | `/api/users/{id}` | ❌ | - |
| DELETE | `/api/users/{id}` | ❌ | - |

### Orders
| Method | Endpoint | Cached | TTL |
|--------|----------|--------|-----|
| GET | `/api/orders` | ✅ | 600s |
| GET | `/api/orders/{id}` | ✅ | 300s |
| GET | `/api/orders/user/{userId}` | ✅ | 600s |
| POST | `/api/orders` | ❌ | - |
| PUT | `/api/orders/{id}/status` | ❌ | - |
| DELETE | `/api/orders/{id}` | ❌ | - |

---

## Example Usage with Postman

### 1. Get All Products (Cached)
```
GET https://localhost:7001/api/products
```

### 2. Get Product by ID (Cached)
```
GET https://localhost:7001/api/products/1
```

### 3. Create Product (NOT cached)
```
POST https://localhost:7001/api/products
Content-Type: application/json

{
  "name": "Wireless Headphones",
  "description": "Noise-cancelling wireless headphones",
  "price": 199.99,
  "stock": 30
}
```

### 4. Update Product (NOT cached)
```
PUT https://localhost:7001/api/products/1
Content-Type: application/json

{
  "name": "Gaming Laptop",
  "description": "High-performance gaming laptop",
  "price": 1499.99,
  "stock": 8
}
```

---

## Understanding the Architecture

### Flow Diagram
```
HTTP Request
    ↓
ASP.NET Core Controller
    ↓
Service Interface (Proxy)
    ↓
LoggingInterceptor (logs entry/exit & time)
    ↓
CachingInterceptor (checks cache, caches result)
    ↓
Actual Service Implementation
    ↓
Return Result (wrapped in cached response)
```

### Key Components

1. **Services** (`src/Infrastructure/Services/`)
   - Implement interfaces from `src/Application/Interfaces/`
   - Must implement `IInterceptedService` to get proxied
   - Business logic lives here

2. **Interceptors** (`src/Shared/Interceptors/`)
   - `CachingInterceptor`: Handles caching with `[Cached]` attribute
   - `LoggingInterceptor`: Logs method calls and execution times

3. **Service Registration** (`src/Shared/DependencyInjection/`)
   - `AddInterceptedServices()`: Automatically scans and wraps services
   - Uses Scrutor for automatic assembly scanning

---

## Disabling Features

### Disable Caching Globally
```csharp
builder.Services.AddInterceptedServices(
    config =>
    {
        config.EnableCaching = false;  // Disable caching
        config.EnableLogging = true;
    },
    typeof(ProductService).Assembly);
```

### Disable Logging Globally
```csharp
builder.Services.AddInterceptedServices(
    config =>
    {
        config.EnableCaching = true;
        config.EnableLogging = false;  // Disable logging
    },
    typeof(ProductService).Assembly);
```

---

## Troubleshooting

### "Service not intercepted"
**Check:** Does the service implement `IInterceptedService`?
```csharp
public class MyService : IMyServiceInterface, IInterceptedService  // ← Add this
{
    // ...
}
```

### "Method not caching"
**Check:** Is the method marked with `[Cached]` attribute?
```csharp
public interface IMyService : IInterceptedService
{
    [Cached(ExpirationInSeconds = 300)]  // ← Add this
    Task<DataDto> GetDataAsync(int id);
}
```

### "Tests failing"
**Solution:** Rebuild solution and run tests again
```bash
dotnet clean
dotnet build
dotnet test
```

---

## Next Steps

1. ✅ Run the API
2. ✅ Test an endpoint
3. ✅ Observe caching in action
4. ✅ Run the tests
5. ✅ Review the code structure
6. ✅ Add your own service following the pattern

---

**Need help?** Check the `README.md` for detailed documentation!
