using System.ComponentModel.DataAnnotations;

namespace UTS_IF133.Dtos;

/// <summary>Kontrak input untuk POST /api/products (terpisah dari entity Product).</summary>
public class CreateProductDto
{
    [Required(ErrorMessage = "Code wajib diisi.")]
    [StringLength(20, ErrorMessage = "Code maksimal 20 karakter.")]
    public string Code { get; set; } = string.Empty;

    [Required(ErrorMessage = "Name wajib diisi.")]
    [StringLength(100, ErrorMessage = "Name maksimal 100 karakter.")]
    public string Name { get; set; } = string.Empty;

    // Price > 0 (batas bawah 0.01 untuk 2 desimal)
    [Range(typeof(decimal), "0.01", "999999999999.99",
        ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true,
        ErrorMessage = "Price harus lebih besar dari 0.")]
    public decimal Price { get; set; }

    [Range(0, int.MaxValue, ErrorMessage = "Stock tidak boleh negatif.")]
    public int Stock { get; set; }

    public bool IsActive { get; set; } = true;
}
