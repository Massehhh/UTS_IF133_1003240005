using UTS_IF133.Models;

namespace UTS_IF133.Dtos;

/// <summary>Kontrak output yang dikirim ke client.</summary>
public record ProductDto(int Id, string Code, string Name, decimal Price, int Stock, bool IsActive)
{
    public static ProductDto FromEntity(Product p) =>
        new(p.Id, p.Code, p.Name, p.Price, p.Stock, p.IsActive);
}
