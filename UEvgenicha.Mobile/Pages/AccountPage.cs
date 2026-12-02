using UEvgenicha.Mobile.Services;

namespace UEvgenicha.Mobile.Pages;

public class AccountPage : ContentPage
{
    private readonly ApiService _api=new();
    private readonly VerticalStackLayout _body=ShopUi.Stack();
    private bool _register;
    public AccountPage() { ShopUi.SetPage(this,"Личный кабинет",_body); Show(); }
    protected override void OnAppearing() { base.OnAppearing(); Show(); }
    private void Show()
    {
        _body.Children.Clear();
        var account=SessionService.Current;
        if(account!=null)
        {
            _body.Children.Add(ShopUi.Card(ShopUi.Text(account.Name,23,true,ShopUi.Green),ShopUi.Text(account.Email),ShopUi.Text(account.RoleText,14,true,ShopUi.Muted)));
            _body.Children.Add(ShopUi.Button("Обновить данные аккаунта",async()=>{
                var refreshed=await _api.MeAsync(); refreshed.Token=account.Token; SessionService.Set(refreshed); Show();
            },true));
            _body.Children.Add(ShopUi.Button("Мои заказы",async()=>await Navigation.PushAsync(new OrdersPage())));
            if(account.IsStaff)_body.Children.Add(ShopUi.Button("Управление магазином",async()=>await Navigation.PushAsync(new AdminPage())));
            _body.Children.Add(ShopUi.Button("Выйти из аккаунта",async()=>{
                try { await _api.LogoutAsync(); } finally { SessionService.Clear(); CartService.Instance.Clear(); Show(); }
            },true));
            return;
        }
        var name=ShopUi.Entry("Имя"); name.MaxLength=120;
        var email=ShopUi.Entry("Электронная почта",keyboard:Keyboard.Email); email.MaxLength=254;
        var password=ShopUi.Entry("Пароль",password:true); password.MaxLength=128;
        var repeat=ShopUi.Entry("Повторите пароль",password:true); repeat.MaxLength=128;
        var form=ShopUi.Stack();
        form.Children.Add(ShopUi.Text(_register?"Создание аккаунта":"Вход в аккаунт",22,true,ShopUi.Green));
        form.Children.Add(ShopUi.Text("У Евгенича · всё для вашего дома",13,false,ShopUi.Muted));
        if(_register)form.Children.Add(name);
        form.Children.Add(email); form.Children.Add(password);
        if(_register){form.Children.Add(repeat);form.Children.Add(ShopUi.Text("Пароль — не менее 8 символов.",12,false,ShopUi.Muted));}
        form.Children.Add(ShopUi.Button(_register?"Зарегистрироваться":"Войти",async()=>{
            string mail=email.Text?.Trim()??"", pwd=password.Text??"";
            if(string.IsNullOrWhiteSpace(mail)||string.IsNullOrEmpty(pwd))throw new InvalidOperationException("Заполните почту и пароль.");
            if(_register)
            {
                if((name.Text?.Trim().Length??0)<2||pwd.Length<8||pwd!=repeat.Text)throw new InvalidOperationException("Проверьте имя, длину пароля и его повтор.");
                await _api.RegisterAsync(name.Text!.Trim(),mail,pwd);
                _register=false; Show();
                await DisplayAlertAsync("Готово","Аккаунт создан. Теперь войдите с указанной почтой и паролем.","ОК");
            }
            else { SessionService.Set(await _api.LoginAsync(mail,pwd)); Show(); }
        }));
        _body.Children.Add(ShopUi.Card(form));
        _body.Children.Add(ShopUi.Button(_register?"Уже есть аккаунт? Войти":"Создать аккаунт",()=>{_register=!_register;Show();return Task.CompletedTask;},true));
        _body.Children.Add(ShopUi.Text("Учебная версия. Используйте демонстрационные данные.",12,false,ShopUi.Muted));
    }
}
