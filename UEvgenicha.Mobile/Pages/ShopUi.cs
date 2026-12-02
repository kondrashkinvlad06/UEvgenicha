using System.Globalization;
using Microsoft.Maui.Controls.Shapes;
using UEvgenicha.Mobile.Services;

namespace UEvgenicha.Mobile.Pages;

// Общий стиль новых страниц. Каталог и корзина остаются в XAML.
internal static class ShopUi
{
    public static readonly Color Green=Color.FromArgb("#28563F");
    public static readonly Color Bg=Color.FromArgb("#F5F7F4");
    public static readonly Color Ink=Color.FromArgb("#222222");
    public static readonly Color Muted=Color.FromArgb("#68736D");
    public static string Money(decimal value)=>value.ToString("N2",CultureInfo.GetCultureInfo("ru-RU"))+" ₽";
    public static Label Text(string text,double size=14,bool bold=false,Color? color=null)=>new()
    { Text=text,FontSize=size,FontAttributes=bold?FontAttributes.Bold:FontAttributes.None,TextColor=color??Ink };
    public static Button Button(string text,Func<Task> action,bool secondary=false)
    {
        var button=new Button {Text=text, BackgroundColor=secondary?Color.FromArgb("#E5EDE5"):Green,
            TextColor=secondary?Green:Colors.White, CornerRadius=10,FontSize=14,MinimumHeightRequest=44};
        button.Clicked+=async (_,_)=>
        {
            if(!button.IsEnabled)return;
            button.IsEnabled=false;
            try { await action(); }
            catch(Exception ex)
            {
                // Страницы показывают ошибки через общий диалог.
                if(Shell.Current?.CurrentPage is Page page) await page.DisplayAlertAsync("Внимание",ex.Message,"ОК");
            }
            finally { button.IsEnabled=true; }
        };
        return button;
    }
    public static Entry Entry(string placeholder,string? value=null,bool password=false,Keyboard? keyboard=null)=>new()
    {Placeholder=placeholder,Text=value,IsPassword=password,Keyboard=keyboard??Keyboard.Default,TextColor=Ink,
        PlaceholderColor=Muted,BackgroundColor=Colors.White,FontSize=15};
    public static Border Card(params View[] children)
    {
        var layout=new VerticalStackLayout {Spacing=8};
        foreach(var child in children)layout.Children.Add(child);
        return new Border {Padding=14, BackgroundColor=Colors.White,Stroke=new SolidColorBrush(Color.FromArgb("#E0E5DF")),StrokeShape=new RoundRectangle {CornerRadius=new CornerRadius(14)},Content=layout};
    }
    public static void SetPage(ContentPage page,string title,VerticalStackLayout body)
    {
        page.Title=title; page.BackgroundColor=Bg; Shell.SetNavBarIsVisible(page,false);
        var grid=new Grid {Padding=16,RowSpacing=12};
        grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto)); grid.RowDefinitions.Add(new RowDefinition(GridLength.Star));
        var header=new Grid {ColumnSpacing=12}; header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto)); header.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        var back=Button("‹ Назад",async()=>{await page.Navigation.PopAsync();});
        var heading=Text(title,24,true,Green); heading.VerticalOptions=LayoutOptions.Center;
        header.Add(back,0,0); header.Add(heading,1,0); grid.Add(header,0,0);
        grid.Add(new ScrollView {Content=body},0,1); page.Content=grid;
    }
    public static VerticalStackLayout Stack()=>new(){Spacing=12};
    public static async Task RequireLogin(Page page)
    { if(SessionService.Current==null)await page.Navigation.PushAsync(new AccountPage()); }
}
