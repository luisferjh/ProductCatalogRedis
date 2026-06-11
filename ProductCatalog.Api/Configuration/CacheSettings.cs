namespace ProductCatalog.Api.Configuration;

public class CacheSettings
{
    public int ProductsListTtlSeconds { get; set; } = 60;
    public int ProductByIdTtlSeconds { get; set; } = 300;
}