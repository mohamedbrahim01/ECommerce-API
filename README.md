# E-Commerce REST API

A layered ASP.NET Core Web API for an online store: product catalog, shopping cart, orders, JWT authentication and role-based authorization (Admin / Customer), backed by SQL Server through Entity Framework Core.

> **Status:** all features below are implemented in code. The solution has **no automated tests** yet, and the
> **initial EF Core migration is not checked in** — you generate it once with one command (see [Database setup](#database-setup)).

## Features

- **Authentication** – registration, login (ASP.NET Core Identity, lockout after 5 failed attempts), JWT access tokens, `GET /api/auth/me`.
- **Authorization** – `Admin` and `Customer` roles. Public registration always creates a *Customer*; admins are provisioned by seeding.
- **Categories** – public read; Admin create / update / delete (deleting a category that still has products returns `409`).
- **Products** – public read; Admin create / update / delete (delete is a *soft delete*: the product is deactivated so order history stays intact).
- **Search, filter, sort, pagination** – text search (name / description / SKU), category, price range, in-stock only, sort by name / price / created, page + page size (max 100).
- **Shopping cart** – one cart per customer; add, change quantity, remove item, clear. Stock is validated on every change.
- **Orders** – checkout converts the cart into an order in a **single transaction** (order + stock decrement + cart cleared). Prices and product names are snapshotted on the order. Customers see their own history and can cancel *pending* orders (stock is returned); admins list all orders and move orders through the status workflow `Pending → Paid → Shipped → Delivered` (cancel allowed from Pending/Paid).
- **Concurrency safety** – `Product.RowVersion` (SQL Server `rowversion`) prevents two buyers from consuming the same stock; conflicts return `409`.
- **Cross-cutting** – DTOs with Data Annotations, Fluent API model configuration, global exception handling (RFC 7807 `ProblemDetails`), Swagger UI with JWT "Authorize" button, health check at `/health`.

## Architecture

```
src/
├── ECommerce.Core            Entities, enums, domain exceptions, repository & unit-of-work interfaces (no dependencies)
├── ECommerce.Application     DTOs (+ validation attributes), service interfaces & implementations, mapping
├── ECommerce.Infrastructure  EF Core DbContext, Fluent configurations, repositories, Identity + JWT, data seeding
└── ECommerce.Api             Controllers, Program.cs, JWT/Swagger setup, global exception handler, appsettings
```

Dependency direction: `Api → Infrastructure → Application → Core` (and `Api → Application`). Business rules live in the Application services; EF Core is only referenced from Infrastructure.

Notes on the entity model: the **User** entity is `ApplicationUser` (`IdentityUser<Guid>`) in `ECommerce.Infrastructure/Identity`, so the Core layer stays free of Identity/EF dependencies. `Cart` and `Order` reference users by `UserId` (a foreign key configured with the Fluent API).

## Technologies

.NET 10 (LTS) · ASP.NET Core Web API · C# · Entity Framework Core 10 (SQL Server) · ASP.NET Core Identity · JWT Bearer authentication · Swashbuckle (Swagger / OpenAPI)

## Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- SQL Server: **LocalDB** (Windows) or **Docker** (any OS, `docker-compose.yml` included)
- EF Core CLI: `dotnet tool install --global dotnet-ef`

## Configuration (no secrets in source control)

`appsettings.json` ships with **empty** secrets. Provide them with [user-secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) (development) or environment variables (everything else). See `src/ECommerce.Api/appsettings.Example.json` for the full shape.

| Setting | Required | Purpose |
|---|---|---|
| `Jwt:Key` | **yes** | HMAC-SHA256 signing key, **≥ 32 characters**. The app refuses to start without it. |
| `Jwt:Issuer`, `Jwt:Audience`, `Jwt:ExpiryMinutes` | has defaults | Token settings |
| `ConnectionStrings:DefaultConnection` | has a LocalDB default | SQL Server connection |
| `Database:MigrateOnStartup` | default `true` | Apply migrations when the API starts |
| `Seed:SampleData` | `true` in Development | Insert sample categories/products when the catalog is empty |
| `Seed:AdminEmail` / `Seed:AdminPassword` | optional | Creates an Admin user when **both** are set |
| `Seed:CustomerEmail` / `Seed:CustomerPassword` | optional | Creates a demo Customer when **both** are set |
| `Swagger:Enabled` | default `false` | Swagger is always on in Development; set `true` to expose it elsewhere |

Password policy: at least 8 characters with upper-case, lower-case, digit and symbol.

Example (development):

```bash
cd src/ECommerce.Api
dotnet user-secrets set "Jwt:Key" "$(openssl rand -base64 48)"
dotnet user-secrets set "Seed:AdminPassword" "<your strong admin password>"
dotnet user-secrets set "Seed:CustomerPassword" "<your strong customer password>"
```

`appsettings.Development.json` already sets the demo emails `admin@ecommerce.local` and `customer@ecommerce.local`.
As environment variables use double underscores, e.g. `Jwt__Key`, `ConnectionStrings__DefaultConnection`.

## Database setup

**Option A – LocalDB (Windows):** nothing to do; the default connection string targets `(localdb)\MSSQLLocalDB`.

**Option B – Docker SQL Server:**

```bash
export MSSQL_SA_PASSWORD='<a strong password>'
docker compose up -d

cd src/ECommerce.Api
dotnet user-secrets set "ConnectionStrings:DefaultConnection" \
  "Server=localhost,1433;Database=ECommerceDb;User Id=sa;Password=$MSSQL_SA_PASSWORD;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

**Create the initial migration (one time).** Migrations are generated by the EF tooling and are not checked in:

```bash
./scripts/create-initial-migration.sh        # or scripts/create-initial-migration.ps1 on Windows
# equivalent to:
dotnet ef migrations add InitialCreate \
  --project src/ECommerce.Infrastructure --startup-project src/ECommerce.Api --output-dir Data/Migrations
```

Commit the generated `Data/Migrations` folder. On startup the API applies pending migrations (`Database:MigrateOnStartup`). You can also apply them manually:

```bash
dotnet ef database update --project src/ECommerce.Infrastructure --startup-project src/ECommerce.Api
```

> If no migrations exist, the API logs a warning and falls back to `EnsureCreated()` so local development still works. Don't mix the two: if you start the API *before* creating a migration, drop the database (`dotnet ef database drop ...`) and then start again with the migration in place. Set `Database:MigrateOnStartup=false` in production and run migrations from your deployment pipeline.

## How to run

```bash
dotnet restore
dotnet build
dotnet run --project src/ECommerce.Api
```

Swagger UI: `http://localhost:5080/swagger` (or `https://localhost:7080/swagger`). Health check: `/health`.

### Using Swagger with JWT

1. `POST /api/auth/login` with a seeded or registered user and copy `accessToken`.
2. Click **Authorize** (top right) and paste the token (without the `Bearer ` prefix).

### Quick curl walkthrough

```bash
BASE=http://localhost:5080

# register (Customer) – returns a token
curl -s -X POST $BASE/api/auth/register -H "Content-Type: application/json" \
  -d '{"email":"jane@example.com","password":"Str0ng!Pass","firstName":"Jane","lastName":"Doe"}'

# browse products (public)
curl -s "$BASE/api/products?search=coffee&sortBy=price&page=1&pageSize=5"

# add to cart and check out
curl -s -X POST $BASE/api/cart/items -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"productId":1,"quantity":2}'
curl -s -X POST $BASE/api/orders -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"shippingAddress":"12 Example Street, Cairo, Egypt"}'
```

## API endpoints

| Method | Route | Access | Description |
|---|---|---|---|
| POST | `/api/auth/register` | Public | Register a Customer; returns a JWT (`201`) |
| POST | `/api/auth/login` | Public | Login; returns a JWT |
| GET | `/api/auth/me` | Authenticated | Current user profile |
| GET | `/api/categories` | Public | List categories |
| GET | `/api/categories/{id}` | Public | Get category |
| POST | `/api/categories` | Admin | Create category |
| PUT | `/api/categories/{id}` | Admin | Update category |
| DELETE | `/api/categories/{id}` | Admin | Delete category (`409` if it has products) |
| GET | `/api/products` | Public | Search / filter / sort / paginate |
| GET | `/api/products/{id}` | Public | Get product (inactive: Admin only) |
| POST | `/api/products` | Admin | Create product |
| PUT | `/api/products/{id}` | Admin | Update product |
| DELETE | `/api/products/{id}` | Admin | Deactivate product (soft delete) |
| GET | `/api/cart` | Customer | Get my cart |
| POST | `/api/cart/items` | Customer | Add product `{productId, quantity}` |
| PUT | `/api/cart/items/{itemId}` | Customer | Set item quantity |
| DELETE | `/api/cart/items/{itemId}` | Customer | Remove item |
| DELETE | `/api/cart` | Customer | Clear cart |
| POST | `/api/orders` | Customer | Create order from cart `{shippingAddress}` |
| GET | `/api/orders` | Customer | My order history (`status`, `page`, `pageSize`) |
| GET | `/api/orders/{id}` | Owner or Admin | Order details |
| POST | `/api/orders/{id}/cancel` | Customer | Cancel my pending order |
| GET | `/api/orders/all` | Admin | All orders (`status`, `page`, `pageSize`) |
| PUT | `/api/orders/{id}/status` | Admin | Change status `{status}` |
| GET | `/health` | Public | Liveness check |

**Product query parameters:** `search`, `categoryId`, `minPrice`, `maxPrice`, `inStockOnly`, `sortBy` (`name` \| `price` \| `created`), `sortDescending`, `page` (default 1), `pageSize` (default 10, max 100), `includeInactive` (honoured for Admin only).

**Paged response shape:** `{ "items": [...], "page": 1, "pageSize": 10, "totalCount": 42, "totalPages": 5, "hasPreviousPage": false, "hasNextPage": true }`

### Status codes

`200` OK · `201` Created · `204` No Content · `400` validation error or business-rule violation (e.g. insufficient stock) · `401` missing/invalid token or bad credentials · `403` wrong role · `404` not found (customers asking for another user's order also get `404`) · `409` conflict (duplicate name/SKU/email, category in use, concurrent stock change) · `500` unexpected error (details are logged, never returned).

Errors use `application/problem+json`; validation failures include an `errors` object.

## Design decisions & limitations

- Product delete is a soft delete so historical orders keep valid references.
- Order totals use the price at checkout time; there is no payment integration (`Paid` is set manually by an Admin).
- Cart endpoints are for the `Customer` role. Admin accounts manage the catalog and orders.
- No refresh tokens, email confirmation, password reset, rate limiting or CORS policy are implemented.
- NuGet packages are referenced with floating patch versions (`10.0.*`) for the Microsoft packages; pin or use lock files (`RestorePackagesWithLockFile`) for reproducible production builds.
