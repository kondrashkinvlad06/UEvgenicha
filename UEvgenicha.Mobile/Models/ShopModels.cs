namespace UEvgenicha.Mobile.Models;

public class Account
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "customer";
    public string? Token { get; set; }
    public bool IsStaff => Role is "seller" or "owner";
    public string RoleText => Role switch { "owner"=>"Владелец", "seller"=>"Продавец", _=>"Покупатель" };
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
    public decimal Total { get; set; }
    public string StatusText => Status switch {"new"=>"Новый", "ready"=>"Готов к выдаче", "completed"=>"Выполнен", "cancelled"=>"Отменён", _=>Status};
}
public class OrderLineInfo
{
    public long ProductId { get; set; }
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
}
public class OrderResult
{
    public long Id { get; set; }
    public decimal Total { get; set; }
    public string Status { get; set; } = "";
}
public class SalesStatistics
{
    public int Year { get; set; }
    public int Month { get; set; }
    public long Orders { get; set; }
    public long Quantity { get; set; }
    public decimal Revenue { get; set; }
}
