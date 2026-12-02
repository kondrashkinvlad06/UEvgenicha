
using UEvgenicha.Mobile.Models;
using UEvgenicha.Mobile.Services;

namespace UEvgenicha.Mobile.Pages
{
    public partial class CartPage : ContentPage
    {
        private readonly CartService _cart =
            CartService.Instance;

        private readonly ApiService _api = new();
        private bool _submitting;

        public CartPage()
        {
            InitializeComponent();
        }

        protected override void OnAppearing()
        {
            base.OnAppearing();
            RefreshCart();
        }

        private void RefreshCart()
        {
            CartView.ItemsSource = null;
            CartView.ItemsSource = _cart.Items.ToList();

            QuantityLabel.Text =
                $"Количество товаров: {_cart.TotalQuantity}";

            TotalLabel.Text =
                $"Итого: {ShopUi.Money(_cart.TotalPrice)}";

            CheckoutButton.IsEnabled =
                _cart.TotalQuantity > 0 && !_submitting;
        }

        private async void OnPlusClicked(
            object sender, EventArgs e)
        {
            if (_submitting) return;
            if (sender is Button button &&
                button.CommandParameter is CartItem item)
            {
                if (!_cart.AddProduct(item.Product))
                {
                    await DisplayAlertAsync(
                        "Внимание",
                        "Недостаточно товара в наличии.",
                        "ОК");
                }

                RefreshCart();
            }
        }

        private void OnMinusClicked(
            object sender, EventArgs e)
        {
            if (_submitting) return;
            if (sender is Button button &&
                button.CommandParameter is CartItem item)
            {
                _cart.DecreaseQuantity(item.Product.Id);
                RefreshCart();
            }
        }

        private void OnRemoveClicked(
            object sender, EventArgs e)
        {
            if (_submitting) return;
            if (sender is Button button &&
                button.CommandParameter is CartItem item)
            {
                _cart.RemoveProduct(item.Product.Id);
                RefreshCart();
            }
        }

        private async void OnClearClicked(
            object sender, EventArgs e)
        {
            if (_submitting) return;
            bool confirm = await DisplayAlertAsync(
                "Очистка корзины",
                "Удалить все товары из корзины?",
                "Да", "Нет");

            if (confirm)
            {
                _cart.Clear();
                RefreshCart();
            }
        }

        private async void OnBackClicked(
            object sender, EventArgs e)
        {
            if (_submitting) return;
            await Navigation.PopAsync();
        }

        private async void OnCheckoutClicked(
            object sender, EventArgs e)
        {
            if (_submitting || _cart.TotalQuantity == 0) return;
            if (SessionService.Current == null)
            {
                await Navigation.PushAsync(new AccountPage());
                return;
            }
            if (SessionService.Current.Role != "customer")
            {
                await DisplayAlertAsync("Внимание", "Для оформления заказа войдите как покупатель.", "ОК");
                return;
            }
            _submitting = true;
            CheckoutButton.IsEnabled = false;
            try
            {
                var snapshot = _cart.Items.Select(i => new CartItem { Product=i.Product, Quantity=i.Quantity }).ToList();
                if (!await DisplayAlertAsync("Подтверждение заказа",
                    $"Самовывоз из магазина, оплата при получении.\nСумма: {ShopUi.Money(_cart.TotalPrice)}", "Оформить", "Отмена")) return;
                var order = await _api.CreateOrderAsync(snapshot);
                _cart.Clear();
                await DisplayAlertAsync("Заказ оформлен", $"Заказ №{order.Id}. Сумма: {ShopUi.Money(order.Total)}. Ожидайте готовности к выдаче.", "ОК");
                await Navigation.PopAsync();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync("Не удалось оформить заказ", ex.Message, "ОК");
            }
            finally { _submitting = false; RefreshCart(); }
        }
    }
}
