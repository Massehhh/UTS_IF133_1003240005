using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using UTS_IF133.Data;
using UTS_IF133.Dtos;
using UTS_IF133.Models;

namespace UTS_IF133.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly ILogger<ProductsController> _logger;

    public ProductsController(AppDbContext db, ILogger<ProductsController> logger)
    {
        _db = db;
        _logger = logger;
    }

    // GET /api/products -> 200 OK
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> GetAll()
    {
        var products = await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .ToListAsync();

        return Ok(products.Select(ProductDto.FromEntity));
    }

    // GET /api/products/{id} -> 200 OK | 404 Not Found
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProductDto>> GetById(int id)
    {
        var product = await _db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
            return NotFoundProblem(id);

        return Ok(ProductDto.FromEntity(product));
    }

    // POST /api/products -> 201 Created | 400 (otomatis oleh [ApiController]) | 409 Conflict
    [HttpPost]
    public async Task<ActionResult<ProductDto>> Create(CreateProductDto dto)
    {
        var code = dto.Code.Trim();

        if (await _db.Products.AnyAsync(p => p.Code == code))
            return DuplicateCodeProblem(code);

        var product = new Product
        {
            Code = code,
            Name = dto.Name.Trim(),
            Price = dto.Price,
            Stock = dto.Stock,
            IsActive = dto.IsActive
        };

        _db.Products.Add(product);

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Race condition: dua request dengan Code sama bersamaan
            return DuplicateCodeProblem(code);
        }

        _logger.LogInformation("Product created. Id={Id} Code={Code}", product.Id, product.Code);

        return CreatedAtAction(nameof(GetById), new { id = product.Id }, ProductDto.FromEntity(product));
    }

    // PUT /api/products/{id} -> 204 No Content | 400 | 404 | 409
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateProductDto dto)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null)
            return NotFoundProblem(id);

        var code = dto.Code.Trim();

        if (await _db.Products.AnyAsync(p => p.Code == code && p.Id != id))
            return DuplicateCodeProblem(code);

        product.Code = code;
        product.Name = dto.Name.Trim();
        product.Price = dto.Price;
        product.Stock = dto.Stock;
        product.IsActive = dto.IsActive;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            return DuplicateCodeProblem(code);
        }

        _logger.LogInformation("Product updated. Id={Id}", id);
        return NoContent();
    }

    // DELETE /api/products/{id} -> 204 No Content | 404 Not Found
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var product = await _db.Products.FindAsync(id);
        if (product is null)
            return NotFoundProblem(id);

        _db.Products.Remove(product);
        await _db.SaveChangesAsync();

        _logger.LogInformation("Product deleted. Id={Id}", id);
        return NoContent();
    }

    // ---------- helper ----------
    private ObjectResult NotFoundProblem(int id) =>
        Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Produk tidak ditemukan",
                detail: $"Produk dengan id {id} tidak ditemukan.");

    private ObjectResult DuplicateCodeProblem(string code) =>
        Problem(statusCode: StatusCodes.Status409Conflict,
                title: "Code produk duplikat",
                detail: $"Produk dengan code '{code}' sudah ada.");

    // SQLite error code 19 = SQLITE_CONSTRAINT (termasuk UNIQUE)
    private static bool IsUniqueViolation(DbUpdateException ex) =>
        ex.InnerException is SqliteException { SqliteErrorCode: 19 };
}
