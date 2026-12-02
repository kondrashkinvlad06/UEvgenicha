using UEvgenicha.Mobile.Models;
using UEvgenicha.Mobile.Services;

namespace UEvgenicha.Mobile.Pages;

public class OrdersPage : ContentPage
{
    private readonly ApiService _api=new();
    private readonly VerticalStackLayout _body=ShopUi.Stack();
    private readonly bool _all;
    private bool _loading;
    public OrdersPage(bool all=false)
    { _all=all; ShopUi.SetPage(this,all?"Заказы магазина":"Мои заказы",_body); }
    protected override async void OnAppearing(){base.OnAppearing();await Load();}
    private async Task Load()
    {
        if(_loading)return; _loading=true; _body.Children.Clear();
        try
        {
            _body.Children.Add(ShopUi.Button("Обновить",Load,true));
            if(SessionService.Current==null)
            {
                _body.Children.Add(ShopUi.Text("Войдите в аккаунт, чтобы увидеть заказы."));
                _body.Children.Add(ShopUi.Button("Войти",()=>ShopUi.RequireLogin(this))); return;
            }
            var orders=await _api.GetOrdersAsync(_all);
            if(orders.Count==0)_body.Children.Add(ShopUi.Card(ShopUi.Text("Заказов пока нет",18,true,ShopUi.Green)));
            foreach(var order in orders)ShowOrder(order);
        }
        catch(Exception ex){_body.Children.Add(ShopUi.Text(ex.Message,14,false,ShopUi.Muted));}
        finally{_loading=false;}
    }
    private void ShowOrder(OrderInfo order)
    {
        var content=ShopUi.Stack();
        content.Children.Add(ShopUi.Text($"Заказ №{order.Id} · {order.StatusText}",18,true,ShopUi.Green));
        content.Children.Add(ShopUi.Text(order.CreatedAt.ToUniversalTime().AddHours(5).ToString("dd.MM.yyyy HH:mm")+" (время магазина)",12,false,ShopUi.Muted));
        if(_all)content.Children.Add(ShopUi.Text(order.CustomerName+" · "+order.CustomerEmail));
        foreach(var item in order.Items)content.Children.Add(ShopUi.Text($"{item.Name} × {item.Quantity} — {ShopUi.Money(item.UnitPrice*item.Quantity)}"));
        content.Children.Add(ShopUi.Text("Итого: "+ShopUi.Money(order.Total),19,true,ShopUi.Green));
        content.Children.Add(ShopUi.Text("Самовывоз · оплата при получении",12,false,ShopUi.Muted));
        if(_all && order.Status=="new")content.Children.Add(ShopUi.Button("Готов к выдаче",()=>Change(order,"ready")));
        if(_all && order.Status=="ready")content.Children.Add(ShopUi.Button("Подтвердить оплату и выдачу",()=>Change(order,"completed")));
        if(order.Status=="new"||(_all && order.Status=="ready"))content.Children.Add(ShopUi.Button("Отменить заказ",()=>Change(order,"cancelled"),true));
        _body.Children.Add(ShopUi.Card(content));
    }
    private async Task Change(OrderInfo order,string status)
    {
        string message=status switch {"cancelled"=>"Отменить заказ и вернуть товары в остатки?", "completed"=>"Подтвердить получение оплаты и выдачу заказа?",_=>"Заказ собран и готов к выдаче?"};
        if(!await DisplayAlertAsync("Подтверждение",message,"Да","Нет"))return;
        await _api.ChangeStatusAsync(order.Id,status); await Load();
    }
}
