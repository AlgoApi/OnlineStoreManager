namespace OnlineStoreManager.Models;

public sealed class CartItem
{
    public int ProductId { get; set; }
    public string Sku { get; set; } = "";
    public string ProductName { get; set; } = "";
    public string ProductType { get; set; } = ProductTypes.Physical;
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal LineTotal => Quantity * UnitPrice;
    public bool RequiresDelivery => ProductType == ProductTypes.Physical;
}
