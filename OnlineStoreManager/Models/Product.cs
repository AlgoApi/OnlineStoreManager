namespace OnlineStoreManager.Models;

public sealed class Product
{
    public int Id { get; set; }
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public string ProductType { get; set; } = ProductTypes.Physical;
    public decimal Price { get; set; }
    public int StockQuantity { get; set; }
    public string? DigitalDownloadUrl { get; set; }
    public decimal? WeightKg { get; set; }
    public bool IsActive { get; set; } = true;

    public bool IsDigital => ProductType == ProductTypes.Digital;

    public override string ToString() => $"{Sku} - {Name} ({Price:C})";
}
