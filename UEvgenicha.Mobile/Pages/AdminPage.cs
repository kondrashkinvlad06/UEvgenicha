using System.Globalization;
using UEvgenicha.Mobile.Models;
using UEvgenicha.Mobile.Services;

namespace UEvgenicha.Mobile.Pages;

public class AdminPage : ContentPage
{
    private readonly VerticalStackLayout _body=ShopUi.Stack();
    public AdminPage(){ShopUi.SetPage(this,"Управление",_body);}
    protected override void OnAppearing()
    {
        base.OnAppearing(); _body.Children.Clear();
        var account=SessionService.Current;
        if(account?.IsStaff!=true){_body.Children.Add(ShopUi.Text("Необходимо войти как сотрудник магазина."));return;}
        _body.Children.Add(ShopUi.Card(ShopUi.Text("Панель сотрудника",22,true,ShopUi.Green),ShopUi.Text(account.RoleText)));
        _body.Children.Add(ShopUi.Button("Товары и остатки",async()=>await Navigation.PushAsync(new AdminProductsPage())));
        _body.Children.Add(ShopUi.Button("Обработка заказов",async()=>await Navigation.PushAsync(new OrdersPage(true))));
        if(account.Role=="owner")_body.Children.Add(ShopUi.Button("Статистика продаж",async()=>await Navigation.PushAsync(new StatisticsPage())));
    }
}

public class AdminProductsPage : ContentPage
{
    private readonly ApiService _api=new();
    private readonly VerticalStackLayout _body=ShopUi.Stack();
    private bool _loading;
    public AdminProductsPage(){ShopUi.SetPage(this,"Товары",_body);}
    protected override async void OnAppearing(){base.OnAppearing();await Load();}
    private async Task Load()
    {
        if(_loading)return;_loading=true;_body.Children.Clear();
        try
        {
            _body.Children.Add(ShopUi.Button("+ Добавить товар",async()=>await Navigation.PushAsync(new ProductEditPage())));
            _body.Children.Add(ShopUi.Button("Обновить список",Load,true));
            foreach(var p in await _api.GetAdminProductsAsync())
            {
                var edit=ShopUi.Button("Редактировать",async()=>await Navigation.PushAsync(new ProductEditPage(p)));
                var del=ShopUi.Button("Удалить / скрыть",async()=>{
                    if(!await DisplayAlertAsync("Удаление",$"Удалить «{p.Name}»? Если есть история заказов, товар будет скрыт.","Да","Нет"))return;
                    await _api.DeleteProductAsync(p.Id);await Load();
                },true);
                _body.Children.Add(ShopUi.Card(ShopUi.Text(p.Name,18,true,ShopUi.Green),ShopUi.Text($"{ShopUi.Money(p.Price)} · остаток: {p.Stock} шт."),ShopUi.Text(p.Active?"В каталоге":"Скрыт",12,false,ShopUi.Muted),edit,del));
            }
        }
        catch(Exception ex){_body.Children.Add(ShopUi.Text(ex.Message));}
        finally{_loading=false;}
    }
}

public class ProductEditPage : ContentPage
{
    private readonly ApiService _api=new();
    private readonly VerticalStackLayout _body=ShopUi.Stack();
    private readonly Product _product;
    private bool _loaded;
    public ProductEditPage(Product? product=null)
    {
        _product=product??new Product{Active=true}; ShopUi.SetPage(this,product==null?"Новый товар":"Редактирование",_body);
    }
    protected override async void OnAppearing()
    {
        base.OnAppearing();if(_loaded)return;_loaded=true;
        try
        {
            var categories=await _api.GetCategoriesAsync();
            var images=await _api.GetImagesAsync(); images.Insert(0,"Без изображения");
            var category=new Picker{Title="Категория",ItemsSource=categories,ItemDisplayBinding=new Binding(nameof(Category.Name)),TextColor=ShopUi.Ink,BackgroundColor=Colors.White};
            category.SelectedItem=categories.FirstOrDefault(c=>c.Id==_product.CategoryId)??categories.FirstOrDefault();
            var image=new Picker{Title="Изображение",ItemsSource=images,TextColor=ShopUi.Ink,BackgroundColor=Colors.White};
            image.SelectedIndex=Math.Max(0,images.IndexOf(_product.ImageUrl??""));
            var name=ShopUi.Entry("Название",_product.Name);name.MaxLength=150;
            var description=new Editor{Text=_product.Description,Placeholder="Описание",AutoSize=EditorAutoSizeOption.TextChanges,MinimumHeightRequest=75,MaxLength=2000,BackgroundColor=Colors.White,TextColor=ShopUi.Ink};
            var price=ShopUi.Entry("Цена, ₽",_product.Id==0?null:_product.Price.ToString("0.00",CultureInfo.InvariantCulture),keyboard:Keyboard.Numeric);
            var stock=ShopUi.Entry("Остаток, шт.",_product.Stock.ToString(CultureInfo.InvariantCulture),keyboard:Keyboard.Numeric);
            var active=new Switch{IsToggled=_product.Active,OnColor=ShopUi.Green};
            var form=ShopUi.Stack();
            form.Children.Add(ShopUi.Text("Категория",14,true));form.Children.Add(category);
            form.Children.Add(ShopUi.Text("Название",14,true));form.Children.Add(name);
            form.Children.Add(ShopUi.Text("Описание",14,true));form.Children.Add(description);
            form.Children.Add(ShopUi.Text("Цена, ₽",14,true));form.Children.Add(price);
            form.Children.Add(ShopUi.Text("Количество в наличии",14,true));form.Children.Add(stock);
            form.Children.Add(ShopUi.Text("Изображение из папки сервера",14,true));form.Children.Add(image);
            form.Children.Add(ShopUi.Text("Показывать в каталоге",14,true));form.Children.Add(active);
            form.Children.Add(ShopUi.Button("Сохранить",async()=>{
                string n=name.Text?.Trim()??"";
                if(n.Length<2||category.SelectedItem is not Category c)throw new InvalidOperationException("Укажите название и категорию.");
                if(!decimal.TryParse((price.Text??"").Replace(',','.'),NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out decimal cost)||cost<=0||cost>9999999999.99m||decimal.Round(cost,2)!=cost)throw new InvalidOperationException("Введите положительную цену (не более двух знаков после запятой).");
                if(!int.TryParse(stock.Text,out int count)||count<0||count>1000000)throw new InvalidOperationException("Остаток должен быть целым числом от 0 до 1 000 000.");
                var p=new Product {Id=_product.Id,CategoryId=c.Id,Name=n,Description=description.Text,Price=cost,Stock=count,ImageUrl=image.SelectedIndex>0?image.SelectedItem as string:null,Active=active.IsToggled};
                await _api.SaveProductAsync(p); await DisplayAlertAsync("Готово","Товар сохранён.","ОК"); await Navigation.PopAsync();
            }));
            _body.Children.Add(ShopUi.Card(form));
        }
        catch(Exception ex){_body.Children.Add(ShopUi.Text(ex.Message));_body.Children.Add(ShopUi.Button("Назад",async()=>await Navigation.PopAsync(),true));}
    }
}

public class StatisticsPage : ContentPage
{
    private readonly ApiService _api=new();
    private readonly VerticalStackLayout _body=ShopUi.Stack();
    private readonly VerticalStackLayout _results=ShopUi.Stack();
    public StatisticsPage()
    {
        ShopUi.SetPage(this,"Статистика",_body);
        var now=DateTime.UtcNow.AddHours(5);
        var months=new List<string>{"Январь","Февраль","Март","Апрель","Май","Июнь","Июль","Август","Сентябрь","Октябрь","Ноябрь","Декабрь"};
        var month=new Picker{Title="Месяц",ItemsSource=months,SelectedIndex=now.Month-1,TextColor=ShopUi.Ink};
        var year=ShopUi.Entry("Год",now.Year.ToString(),keyboard:Keyboard.Numeric);
        _body.Children.Add(ShopUi.Card(ShopUi.Text("Период отчёта",18,true),month,year,ShopUi.Button("Сформировать отчёт",async()=>{
            if(!int.TryParse(year.Text,out int y)||y<2000||y>2099||month.SelectedIndex<0)throw new InvalidOperationException("Выберите месяц и год.");
            var stats=await _api.GetStatisticsAsync(y,month.SelectedIndex+1);_results.Children.Clear();
            _results.Children.Add(ShopUi.Card(ShopUi.Text("Выручка по завершённым заказам",14,true,ShopUi.Muted),ShopUi.Text(ShopUi.Money(stats.Revenue),30,true,ShopUi.Green),ShopUi.Text($"Заказов: {stats.Orders}"),ShopUi.Text($"Продано единиц: {stats.Quantity}")));
        })));
        _body.Children.Add(ShopUi.Text("Учитываются только выполненные электронные заказы, оформленные в выбранном месяце. Это выручка, не прибыль. Офлайн-продажи в 1С не учитываются.",13,false,ShopUi.Muted));
        _body.Children.Add(_results);
    }
}
