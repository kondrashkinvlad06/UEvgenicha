
namespace UEvgenicha.Mobile.Models
{
    public class CartItem
    {
        public Product Product { get; set; } = new();

        public int Quantity { get; set; } = 1;

        public decimal TotalPrice =>
            Product.Price * Quantity;

        public string TotalPriceText =>
            $"{TotalPrice.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))} ₽";
    }
}
