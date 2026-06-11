namespace ProductCatalog.Api.Dtos;

public record ProductDto(
    int Id,
    string Sku,
    string Name,
    string? Description,
    string Category,
    decimal Price,
    int StockQuantity
);