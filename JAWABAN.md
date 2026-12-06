# Jawaban UTS IF133 – Soal 1 dan Soal 3

## Soal 1a – Fungsi dan hubungan komponen

| Komponen | Fungsi |
|---|---|
| **Program.cs** | Titik masuk aplikasi. Membangun host, mendaftarkan service ke DI container (Controllers, DbContext, Swagger, error handler) dan menyusun middleware pipeline (exception handler, Swagger, routing/MapControllers). |
| **appsettings.json** | Konfigurasi eksternal: connection string (`DefaultConnection`), level logging, AllowedHosts. Dibaca lewat `IConfiguration`, sehingga konfigurasi dapat diubah tanpa kompilasi ulang (mis. `appsettings.Development.json`). |
| **Controller** | Menerima request HTTP lewat routing dan atribut `[HttpGet]`, `[HttpPost]`, dst. Menjalankan model binding dan validasi, memanggil DbContext, lalu mengembalikan `IActionResult` dengan status code yang sesuai. Hanya mengurus lapisan HTTP. |
| **DbContext** | Jembatan ke database lewat EF Core. `DbSet<Product>` merepresentasikan tabel, `OnModelCreating` mengatur skema (panjang kolom, unique index), dan LINQ diterjemahkan menjadi SQL. Juga dasar pembuatan migration. |
| **Swagger/OpenAPI** | Membuat dokumen spesifikasi API dari controller (Swashbuckle) beserta UI interaktif untuk mencoba endpoint dan membuktikan pengujian. |

**Keterkaitan:** `Program.cs` membaca connection string dari `appsettings.json`, lalu mendaftarkan `AppDbContext` (SQLite) ke DI. Controller menerima `AppDbContext` lewat constructor injection dan memakainya untuk mengakses database. Swagger yang didaftarkan di `Program.cs` membaca metadata controller dan menampilkannya sebagai dokumentasi/UI uji.

## Soal 1b – Alur `GET /api/products/5`

1. **Client** (browser/Swagger/Postman) mengirim `GET /api/products/5` dengan header `Accept: application/json`.
2. **Kestrel** menerima request dan meneruskannya ke **middleware pipeline** (exception handler, status code pages, dst.).
3. **Routing** mencocokkan URL ke `ProductsController.GetById(int id)` (`api/[controller]` + `{id:int}`). Model binding mengisi `id = 5`.
4. **DI** membuat instance `ProductsController` dan menyuntikkan `AppDbContext` (scoped per request).
5. Action memanggil `await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == 5)`.
6. **EF Core** menerjemahkan LINQ menjadi SQL (`SELECT ... FROM Products WHERE Id = 5 LIMIT 1`), lalu mengeksekusinya di **SQLite**.
7. Hasilnya dipetakan ke entity, lalu ke `ProductDto`.
   - **Ditemukan → `200 OK`**. Objek diserialisasi `System.Text.Json` menjadi JSON (camelCase), misalnya `{"id":5,"code":"PRD-005",...}`.
   - **Tidak ditemukan (null) → `404 Not Found`**. Body berupa ProblemDetails JSON: `{"status":404,"title":"Produk tidak ditemukan",...}`.
8. Respons melewati pipeline kembali ke Kestrel dan sampai ke client.

---

## Soal 3a – DTO dan validasi

Kode lengkap ada di `Dtos/CreateProductDto.cs`:

```csharp
public class CreateProductDto
{
    [Required, StringLength(20)]                  public string Code  { get; set; } = "";
    [Required, StringLength(100)]                 public string Name  { get; set; } = "";
    [Range(typeof(decimal), "0.01", "999999999999.99")] public decimal Price { get; set; }   // > 0
    [Range(0, int.MaxValue)]                      public int Stock { get; set; }             // tidak negatif
    public bool IsActive { get; set; } = true;
}
```

DTO memisahkan kontrak API dari entity `Product`, sehingga client tidak bisa mengisi `Id` dan perubahan skema database tidak otomatis mengubah kontrak API. Karena controller memakai `[ApiController]`, model yang tidak valid otomatis menghasilkan `400 Bad Request` (ValidationProblemDetails) sebelum action dijalankan.

## Soal 3b – Status code

| Skenario | Status | Alasan |
|---|---|---|
| Payload tidak valid | **400 Bad Request** | Request tidak memenuhi aturan validasi, sehingga kesalahan ada di sisi client. |
| Produk tidak ditemukan | **404 Not Found** | Resource dengan id tersebut tidak ada. |
| Create berhasil | **201 Created** | Resource baru dibuat. Header `Location` menunjuk ke `GET /api/products/{id}` (CreatedAtAction). |
| Code produk duplikat | **409 Conflict** | Data valid, tetapi bertabrakan dengan keadaan resource yang sudah ada (Code harus unik). |
| Exception internal tak terduga | **500 Internal Server Error** | Kegagalan di sisi server yang bukan kesalahan client. |

## Soal 3c – Error handling terpusat dan logging aman

**Rancangan:** `GlobalExceptionHandler` (`IExceptionHandler`) didaftarkan lewat `AddExceptionHandler` dan `UseExceptionHandler()`. Semua exception yang tidak tertangani masuk ke satu tempat, tidak ada `try/catch` berulang di controller. Handler melakukan dua hal:

1. **Mencatat log** lengkap (exception + stack trace, TraceId, method, path) dengan `ILogger` secara terstruktur, hanya di sisi server (console/file/log sink).
2. **Mengembalikan ProblemDetails** (RFC 9457/7807) yang generik dan konsisten, memakai `IProblemDetailsService`. Validasi (400), 404, dan 409 juga memakai format ProblemDetails yang sama.

Contoh respons 500:
```json
{
  "type": "https://tools.ietf.org/html/rfc9110#section-15.6.1",
  "title": "Terjadi kesalahan pada server",
  "status": 500,
  "detail": "Terjadi kesalahan internal. Silakan coba lagi atau hubungi administrator dengan menyertakan traceId.",
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-00"
}
```

**Tidak boleh diekspos ke client:** stack trace, pesan exception mentah, nama class/namespace/path file, query SQL dan struktur tabel/kolom, connection string, password, API key atau secret lain, serta versi framework/server dan data pribadi pengguna. `traceId` boleh dikirim karena dipakai untuk menghubungkan keluhan client dengan log server. Dengan `UseExceptionHandler()` (bukan `UseDeveloperExceptionPage`) detail ini tidak bocor, termasuk saat Development.
