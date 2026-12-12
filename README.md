# E-commerce Web API

ASP.NET Core Web API (.NET 10) with EF Core, built step by step across the course sessions.
Domain: categories, products, customers and orders (with order lines).

## Session 1: full CRUD

- `Create / Update / Delete / GetAll / GetById` endpoints for **Categories, Products, Customers, Orders**
- EF Core (SQLite), DTOs (`records` with validation attributes) and `async/await` everywhere
- Business rules: unknown category/customer/product -> `400`, duplicate email or deleting a used
  category/product/customer -> `409`, missing id -> `404`

### Run

```bash
cd src/EcommerceApi
dotnet run --urls http://localhost:5205
```

OpenAPI document (Development): `http://localhost:5205/openapi/v1.json`

## Session 2: EF Core configuration, migrations and seeding

- One `IEntityTypeConfiguration<T>` class per entity (`Data/Configurations`), loaded with
  `ApplyConfigurationsFromAssembly`: max lengths, unique indexes (category name, customer email),
  `DeleteBehavior`, and a `CHECK (Quantity > 0)` constraint on order lines
- Real migrations (`Data/Migrations`) applied on startup with `Database.MigrateAsync()`
- First-run seed data loaded from `Data/Seeding/seed.json` by `StoreSeeder` (idempotent)
- Duplicate category name -> `409`

## Session 3: Filters

Registered globally in `Program.cs`:

| Filter | Type | What it does |
|---|---|---|
| `ActionTimingFilter` | `IAsyncActionFilter` | Adds an `X-Elapsed-Ms` response header |
| `ActionLoggingFilter` | `IActionFilter` | Logs the action, its arguments and its result |
| `ExceptionHandlingFilter` | `IExceptionFilter` | Converts exceptions to `ProblemDetails` (`DbUpdateException` -> 409, `KeyNotFoundException` -> 404, anything else -> 500, message only in Development) |

`DiagnosticsController` (`/api/diagnostics/slow|error|missing`) exists only to demonstrate them.

## Session 4: Interceptors and middleware

**EF Core interceptors** (`Data/Interceptors`, registered on the `DbContext`):

- `SoftDeleteInterceptor` - `Remove()` on any `BaseEntity` becomes `IsDeleted = true` instead of a real `DELETE`.
  Every config adds `HasQueryFilter(e => !e.IsDeleted)`, and the unique indexes only apply to rows that are not deleted,
  so a deleted name/email can be reused.
- `AuditInterceptor` - fills `CreatedAt` on insert and `ModifiedAt` on update (also on soft delete).
  It is registered after the soft-delete one on purpose.

**Middleware** (`Middleware`, registered in this order):

1. `CorrelationIdMiddleware` - reads/creates `X-Correlation-Id`, returns it in the response and adds it to the log scope
2. `RequestLoggingMiddleware` - one line per request: method, path, status, duration, correlation id
3. `UnhandledExceptionMiddleware` - safety net for errors outside MVC (the exception filter only covers controllers)

Entities now inherit `BaseEntity` (`Id`, `CreatedAt`, `ModifiedAt`, `IsDeleted`); migration `AddAuditAndSoftDelete`.

## Session 5: Tests, Docker and CI

- **Integration tests** (`tests/EcommerceApi.Tests`, xUnit + `WebApplicationFactory`): each test class starts the real app on its
  own temporary SQLite file, so migrations and seeding are exercised too. 9 tests cover CRUD, validation, conflicts,
  order totals, headers added by the filters/middleware and the problem-details error shape.
  Run: `dotnet test`
- **Docker**: multi-stage `Dockerfile` (SDK image to build, ASP.NET image to run). The database file is kept in the `/data` volume.
  `docker compose up --build` then open `http://localhost:8080/api/categories`
- **CI**: `.github/workflows/ci.yml` restores, builds and tests on every push/PR, then builds the Docker image.
