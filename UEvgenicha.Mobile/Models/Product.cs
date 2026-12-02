
namespace UEvgenicha.Mobile.Models
{
    public class Product
    {
        public long Id { get; set; }
        public long CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public decimal Price { get; set; }
        public int Stock { get; set; }
        public string? ImageUrl { get; set; }
        public bool Active { get; set; }

        public string PriceText => $"{Price.ToString("N2", System.Globalization.CultureInfo.GetCultureInfo("ru-RU"))} ₽";

        public string StockText => Stock > 0
            ? $"В наличии: {Stock} шт."
            : "Нет в наличии";

        public string? FullImageUrl
        {
            get
            {
                if (string.IsNullOrWhiteSpace(ImageUrl))
                    return null;

                return new Uri(new Uri(UEvgenicha.Mobile.Services.ApiService.PublicBaseUrl), ImageUrl.TrimStart('/')).AbsoluteUri;
            }
        }
    }
}
