# UTS IF133 – Inventory Product API

Nama: Muhammad Dimas Aryoseno | NIM: 1003240005 | Mata Kuliah: Pemrograman .NET (IF133)

Stack: ASP.NET Core Web API (.NET 8), Entity Framework Core, SQLite, Swagger/OpenAPI.

## Struktur
```
Controllers/ProductsController.cs   endpoint CRUD
Data/AppDbContext.cs                DbContext + konfigurasi entity (unique index Code)
Dtos/                               CreateProductDto, UpdateProductDto, ProductDto
Middleware/GlobalExceptionHandler.cs error handling terpusat (500 ProblemDetails)
Models/Product.cs                   entity
Program.cs, appsettings.json        konfigurasi
```

## Menjalankan
```bash
dotnet tool install --global dotnet-ef      # sekali saja
dotnet restore
dotnet ef migrations add InitialCreate
dotnet ef database update                   # membuat inventory.db
dotnet run                                  # Swagger: http://localhost:5080/swagger
```

## Endpoint
| Method | URL | Sukses | Gagal |
|---|---|---|---|
| GET | /api/products | 200 | – |
| GET | /api/products/{id} | 200 | 404 |
| POST | /api/products | 201 (Location header) | 400, 409 |
| PUT | /api/products/{id} | 204 | 400, 404, 409 |
| DELETE | /api/products/{id} | 204 | 404 |

Contoh body POST:
```json
{ "code": "PRD-001", "name": "Keyboard Mechanical", "price": 750000, "stock": 12, "isActive": true }
```
