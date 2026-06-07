namespace OnlineStoreManager.Models;

public sealed class OrderSummary
{
    public int Id { get; set; }
    public string OrderNumber { get; set; } = "";
    public string CustomerName { get; set; } = "";
    public DateTime OrderDate { get; set; }
    public string Status { get; set; } = "";
    public string PaymentStatus { get; set; } = "";
    public decimal TotalAmount { get; set; }
    public bool DeliveryRequired { get; set; }
    public string? ShippingAddress { get; set; }
    public string DeliveryStatus { get; set; } = "";
    public string? TrackingNumber { get; set; }
}
