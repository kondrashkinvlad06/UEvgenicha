using System.ComponentModel.DataAnnotations;

namespace UEvgenicha.Api.Models;

public class CreateOrderRequest
{
    [Required, MinLength(1), MaxLength(100)]
    public List<OrderLineRequest> Items { get; set; } = new();
}
public class OrderLineRequest
{
    [Range(typeof(long), "1", "9223372036854775807")] public long ProductId { get; set; }
    [Range(1, 100000)] public int Quantity { get; set; }
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal UnitPrice { get; set; }
}
public class OrderStatusRequest
{
    [Required] public string Status { get; set; } = "";
}
public class OrderInfo
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public string CustomerName { get; set; } = "";
    public string CustomerEmail { get; set; } = "";
    public DateTime CreatedAt { get; set; }
    public string Status { get; set; } = "";
    public List<OrderLineInfo> Items { get; set; } = new();
    public decimal Total => Items.Sum(x => x.UnitPrice * x.Quantity);
}
public class OrderLineInfo
{
    public long ProductId { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
