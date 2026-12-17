# Sunrise Bakery 🥖

A demo bakery application built with ASP.NET Core (.NET 8), Entity Framework Core and PostgreSQL.
It follows the same three-service layout as the reference diagram:

```
bakery-store (Web, public :8081) --API_URL--> api-server (Web API, private :8080) --DATABASE_URL--> db (PostgreSQL 17, private :5432)
```

| Service        | Project / Image            | Purpose                                          |
|----------------|----------------------------|--------------------------------------------------|
| `bakery-store` | `src/Bakery.Web`           | Storefront UI (public, port 8081); forwards `/api/*` to the API |
| `api-server`   | `src/Bakery.Api`           | REST API for products and orders                 |
| `db`           | `postgres:17-alpine`       | Stores products and orders                       |

## Run with Docker

```bash
cd BakeryApp
docker compose up --build
```

Open <http://localhost:8081>.

## Run locally (without Docker)

Requires the .NET 8 SDK and a PostgreSQL instance on `localhost:5432` (user `bakery`, password `bakery_password`, database `bakery`).

```bash
dotnet run --project src/Bakery.Api   # http://localhost:5000 (see launchSettings)
dotnet run --project src/Bakery.Web  # set API_URL to the API address, e.g. http://localhost:5000
```

## API

| Method | Route                     | Description                                   |
|--------|---------------------------|-----------------------------------------------|
| GET    | `/api/health`             | Health check                                  |
| GET    | `/api/products`           | List available products (`?category=Cakes`)   |
| GET    | `/api/products/{id}`      | Get one product                               |
| GET    | `/api/orders`             | List orders with items (newest first)         |
| POST   | `/api/orders`             | Place an order                                |

Example order body:

```json
{
  "customerName": "Asha",
  "phone": "9876543210",
  "items": [
    { "productId": 1, "quantity": 2 },
    { "productId": 5, "quantity": 1 }
  ]
}
```

## Configuration

- `DATABASE_URL` (api-server): `postgres://user:password@host:port/database`. If not set, `ConnectionStrings:Default` from `appsettings.json` is used.
- `API_URL` (bakery-store): base URL of the API server.

The database schema is created automatically on startup and the product catalogue is seeded when the products table is empty.
