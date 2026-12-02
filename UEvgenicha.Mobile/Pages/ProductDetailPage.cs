using UEvgenicha.Mobile.Models;
using UEvgenicha.Mobile.Services;
namespace UEvgenicha.Mobile.Pages;
public class ProductDetailPage : ContentPage
{
    public ProductDetailPage(Product product)
    {
        var body=ShopUi.Stack(); ShopUi.SetPage(this,"О товаре",body);
        var image=new Image{Source=product.FullImageUrl,HeightRequest=220,Aspect=Aspect.AspectFit};
        body.Children.Add(ShopUi.Card(image,ShopUi.Text(product.Name,25,true,ShopUi.Green),ShopUi.Text(product.Description??"Описание отсутствует."),ShopUi.Text(product.StockText,13,false,ShopUi.Muted),ShopUi.Text(product.PriceText,26,true,ShopUi.Green),ShopUi.Button("В корзину",async()=>{
            if(!CartService.Instance.AddProduct(product))throw new InvalidOperationException("Недостаточно товара в наличии.");
            await DisplayAlertAsync("Корзина","Товар добавлен.","ОК");
        }),ShopUi.Button("Открыть корзину",async()=>await Navigation.PushAsync(new CartPage()),true)));
    }
}
