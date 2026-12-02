
using UEvgenicha.Mobile.Models;
using UEvgenicha.Mobile.Services;
using UEvgenicha.Mobile.Pages;

namespace UEvgenicha.Mobile
{
    public partial class MainPage : ContentPage
    {
        private readonly ApiService _apiService = new();

        private readonly CartService _cart =
            CartService.Instance;

        private List<Product> _products = new();
        private List<Category> _categories = new();
        private bool _loading;

        public MainPage()
        {
            InitializeComponent();
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();

            UpdateCartButton();

            await LoadProductsAsync();
        }

        private async Task LoadProductsAsync()
        {
            if (_loading) return;
            _loading = true;
            long previousCategory = (CategoryPicker.SelectedItem as Category)?.Id ?? 0;
            try
            {
                LoadingIndicator.IsVisible = true;
                LoadingIndicator.IsRunning = true;

                _products = await _apiService
                    .GetProductsAsync();

                _categories = await _apiService
                    .GetCategoriesAsync();

                _categories.Insert(0, new Category
                {
                    Id = 0,
                    Name = "Все товары"
                });

                _cart.SyncProducts(_products);
                CategoryPicker.ItemsSource = _categories;
                CategoryPicker.SelectedItem = _categories.FirstOrDefault(c => c.Id == previousCategory) ?? _categories[0];

                FilterProducts();
            }
            catch (Exception ex)
            {
                await DisplayAlertAsync(
                    "Ошибка подключения",
                    "Не удалось загрузить данные.\n"
                    + ex.Message,
                    "ОК");
            }
            finally
            {
                _loading = false;
                LoadingIndicator.IsRunning = false;
                LoadingIndicator.IsVisible = false;
            }
        }

        private void OnSearchChanged(
            object sender, TextChangedEventArgs e)
        {
            FilterProducts();
        }

        private void OnCategoryChanged(
            object sender, EventArgs e)
        {
            FilterProducts();
        }

        private void FilterProducts()
        {
            if (ProductsView == null ||
                CategoryPicker == null ||
                ProductSearch == null ||
                CountLabel == null)
                return;

            string search = ProductSearch.Text ?? "";

            var category =
                CategoryPicker.SelectedItem as Category;

            long categoryId = category?.Id ?? 0;

            var result = _products
                .Where(p =>
                    (categoryId == 0 ||
                     p.CategoryId == categoryId)
                    &&
                    (string.IsNullOrWhiteSpace(search) ||
                     p.Name.Contains(
                         search,
                         StringComparison.OrdinalIgnoreCase)))
                .ToList();

            ProductsView.ItemsSource = result;

            CountLabel.Text = $"Товаров: {result.Count}";
        }

        private async void OnAddToCartClicked(
            object sender, EventArgs e)
        {
            if (sender is Button button &&
                button.CommandParameter is Product product)
            {
                if (_cart.AddProduct(product))
                {
                    UpdateCartButton();
                }
                else
                {
                    await DisplayAlertAsync(
                        "Внимание",
                        "Недостаточно товара в наличии.",
                        "ОК");
                }
            }
        }

        private void UpdateCartButton()
        {
            CartButton.Text =
                $"Корзина ({_cart.TotalQuantity})";
        }

        private async void OnCartClicked(
            object sender, EventArgs e)
        {
            await Navigation.PushAsync(new CartPage());
        }
        private async void OnRefreshClicked(object sender, EventArgs e) => await LoadProductsAsync();
        private async void OnAccountClicked(object sender, EventArgs e) => await Navigation.PushAsync(new AccountPage());
        private async void OnOrdersClicked(object sender, EventArgs e) => await Navigation.PushAsync(new OrdersPage());
        private async void OnProductTapped(object sender, TappedEventArgs e)
        {
            if (e.Parameter is Product product) await Navigation.PushAsync(new ProductDetailPage(product));
        }
    }
}
