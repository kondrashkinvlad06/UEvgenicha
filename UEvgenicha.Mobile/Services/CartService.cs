
using UEvgenicha.Mobile.Models;

namespace UEvgenicha.Mobile.Services
{
    public class CartService
    {
        public static CartService Instance { get; } = new();

        private readonly List<CartItem> _items = new();

        private CartService()
        {
        }

        public IReadOnlyList<CartItem> Items => _items;

        public int TotalQuantity =>
            _items.Sum(item => item.Quantity);

        public decimal TotalPrice =>
            _items.Sum(item => item.TotalPrice);

        public bool AddProduct(Product product)
        {
            if (product.Stock <= 0 || !product.Active)
                return false;

            var item = _items.FirstOrDefault(
                x => x.Product.Id == product.Id);

            if (item != null)
            {
                if (item.Quantity >= product.Stock)
                    return false;

                item.Product = product;
                item.Quantity++;
            }
            else
            {
                _items.Add(new CartItem
                {
                    Product = product,
                    Quantity = 1
                });
            }

            return true;
        }

        public void RemoveProduct(long productId)
        {
            _items.RemoveAll(
                x => x.Product.Id == productId);
        }

        public void DecreaseQuantity(long productId)
        {
            var item = _items.FirstOrDefault(
                x => x.Product.Id == productId);

            if (item == null)
                return;

            item.Quantity--;

            if (item.Quantity <= 0)
                _items.Remove(item);
        }

        public void SyncProducts(IEnumerable<Product> products)
        {
            var current = products.ToDictionary(p => p.Id);
            foreach (var item in _items)
            {
                if (current.TryGetValue(item.Product.Id, out var product)) item.Product = product;
                else { item.Product.Active = false; item.Product.Stock = 0; }
            }
        }

        public void Clear()
        {
            _items.Clear();
        }
    }
}
