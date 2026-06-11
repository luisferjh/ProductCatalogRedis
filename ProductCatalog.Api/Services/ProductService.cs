using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using ProductCatalog.Api.Configuration;
using ProductCatalog.Api.Data;
using ProductCatalog.Api.Dtos;
using ProductCatalog.Api.Models;

namespace ProductCatalog.Api.Services;

public class ProductService : IProductService
{
    private const string ProductsListCacheKey = "products:all";

    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly CacheSettings _cacheSettings;

    public ProductService(AppDbContext db, ICacheService cache, IOptions<CacheSettings> options)
    {
        _db = db;
        _cache = cache;
        _cacheSettings = options.Value;
    }

    public async Task<IReadOnlyList<ProductDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var cached = await _cache.GetAsync<List<ProductDto>>(ProductsListCacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var products = await _db.Products
            .AsNoTracking()
            .OrderBy(p => p.Name)
            .ToListAsync(cancellationToken);

        var result = products.Select(Map).ToList();

        await _cache.SetAsync(
            ProductsListCacheKey,
            result,
            TimeSpan.FromSeconds(_cacheSettings.ProductsListTtlSeconds),
            cancellationToken);

        return result;
    }

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var cacheKey = GetProductByIdCacheKey(id);

        var cached = await _cache.GetAsync<ProductDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var product = await _db.Products
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
        {
            return null;
        }

        var dto = Map(product);

        await _cache.SetAsync(
            cacheKey,
            dto,
            TimeSpan.FromSeconds(_cacheSettings.ProductByIdTtlSeconds),
            cancellationToken);

        return dto;
    }

    public async Task<ProductDto> CreateAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        var utcNow = DateTime.UtcNow;

        var product = new Product
        {
            Sku = request.Sku,
            Name = request.Name,
            Description = request.Description,
            Category = request.Category,
            Price = request.Price,
            StockQuantity = request.StockQuantity,
            CreatedAtUtc = utcNow,
            UpdatedAtUtc = utcNow
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync(cancellationToken);

        await _cache.RemoveAsync(ProductsListCacheKey, cancellationToken);

        return Map(product);
    }

    public async Task<bool> UpdateAsync(int id, UpdateProductRequest request, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return false;
        }

        product.Name = request.Name;
        product.Description = request.Description;
        product.Category = request.Category;
        product.Price = request.Price;
        product.StockQuantity = request.StockQuantity;
        product.UpdatedAtUtc = DateTime.UtcNow;

        await _db.SaveChangesAsync(cancellationToken);
        await InvalidateProductCacheAsync(id, cancellationToken);

        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);
        if (product is null)
        {
            return false;
        }

        _db.Products.Remove(product);
        await _db.SaveChangesAsync(cancellationToken);
        await InvalidateProductCacheAsync(id, cancellationToken);
        return true;
    }

    private static string GetProductByIdCacheKey(int id) => $"products:{id}";

    private static ProductDto Map(Product product) =>
        new(
            product.Id,
            product.Sku,
            product.Name,
            product.Description,
            product.Category,
            product.Price,
            product.StockQuantity);

    private Task InvalidateProductCacheAsync(int id, CancellationToken cancellationToken)
    {
        return Task.WhenAll(
            _cache.RemoveAsync(ProductsListCacheKey, cancellationToken),
            _cache.RemoveAsync(GetProductByIdCacheKey(id), cancellationToken));
    }        
}