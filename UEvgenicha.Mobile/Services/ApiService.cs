using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Net.Security;
using System.Security.Cryptography;
using System.Text.Json;
using UEvgenicha.Mobile.Models;

namespace UEvgenicha.Mobile.Services;

public class ApiService
{
    private static string Host => DeviceInfo.Platform == DevicePlatform.Android ? "10.0.2.2" : "localhost";
    public static string PublicBaseUrl =>
#if DEBUG
        $"http://{Host}:5195/";
#else
        $"https://{Host}:7130/";
#endif
    private static readonly HttpClient PublicClient = new(new HttpClientHandler { AllowAutoRedirect = false })
    { BaseAddress = new Uri(PublicBaseUrl), Timeout = TimeSpan.FromSeconds(20) };
    private static readonly HttpClient SecureClient = CreateSecureClient();

    private static HttpClient CreateSecureClient()
    {
        var handler = new HttpClientHandler { AllowAutoRedirect = false };
#if DEBUG
        // Доверяем только конкретному сертификату локального сервера, а не любому сертификату.
        handler.ServerCertificateCustomValidationCallback = (request, cert, chain, errors) =>
        {
            if (errors == SslPolicyErrors.None) return true;
            if (cert == null || request.RequestUri?.Host != Host || request.RequestUri.Port != 7130 ||
                string.IsNullOrEmpty(DevCertificate.Sha256)) return false;
            return DateTime.Now >= cert.NotBefore && DateTime.Now <= cert.NotAfter &&
                string.Equals(Convert.ToHexString(SHA256.HashData(cert.RawData)), DevCertificate.Sha256, StringComparison.OrdinalIgnoreCase);
        };
#endif
        return new HttpClient(handler) { BaseAddress = new Uri($"https://{Host}:7130/"), Timeout = TimeSpan.FromSeconds(25) };
    }

    public async Task<List<Product>> GetProductsAsync() => await PublicClient.GetFromJsonAsync<List<Product>>("api/products") ?? new();
    public async Task<List<Category>> GetCategoriesAsync() => await PublicClient.GetFromJsonAsync<List<Category>>("api/categories") ?? new();

    public Task<Account> LoginAsync(string email, string password) => Send<Account>(HttpMethod.Post,"api/auth/login",new {email,password},false);
    public Task<Account> RegisterAsync(string name,string email,string password) => Send<Account>(HttpMethod.Post,"api/auth/register",new {name,email,password},false);
    public Task<Account> MeAsync() => Send<Account>(HttpMethod.Get,"api/auth/me");
    public Task LogoutAsync() => SendEmpty(HttpMethod.Post,"api/auth/logout");
    public Task<OrderResult> CreateOrderAsync(IEnumerable<CartItem> items) => Send<OrderResult>(HttpMethod.Post,"api/orders",new {items=items.Select(i=>new {productId=i.Product.Id,quantity=i.Quantity,unitPrice=i.Product.Price}).ToArray()});
    public Task<List<OrderInfo>> GetOrdersAsync(bool all=false) => Send<List<OrderInfo>>(HttpMethod.Get,all?"api/orders/all":"api/orders/mine");
    public Task ChangeStatusAsync(long id,string status) => SendEmpty(HttpMethod.Put,$"api/orders/{id}/status",new {status});
    public Task<List<Product>> GetAdminProductsAsync() => Send<List<Product>>(HttpMethod.Get,"api/admin/products");
    public Task<List<string>> GetImagesAsync() => Send<List<string>>(HttpMethod.Get,"api/admin/images");
    public Task SaveProductAsync(Product p) => SendEmpty(p.Id==0?HttpMethod.Post:HttpMethod.Put,p.Id==0?"api/admin/products":$"api/admin/products/{p.Id}",new {p.CategoryId,p.Name,p.Description,p.Price,p.Stock,p.ImageUrl,p.Active});
    public Task DeleteProductAsync(long id) => SendEmpty(HttpMethod.Delete,$"api/admin/products/{id}");
    public Task<SalesStatistics> GetStatisticsAsync(int year,int month) => Send<SalesStatistics>(HttpMethod.Get,$"api/admin/statistics?year={year}&month={month}");

    private async Task<HttpResponseMessage> Request(HttpMethod method,string path,object? body,bool authenticated)
    {
        using var request = new HttpRequestMessage(method,path);
        if(authenticated)
        {
            string? token=SessionService.Current?.Token;
            if(string.IsNullOrEmpty(token)) throw new InvalidOperationException("Войдите в аккаунт.");
            request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
        }
        if(body!=null)request.Content=JsonContent.Create(body);
        HttpResponseMessage response;
        try { response=await SecureClient.SendAsync(request); }
        catch(HttpRequestException ex) { throw new InvalidOperationException("Не удалось установить HTTPS-соединение. Проверьте запуск сервера и выполните SETUP.cmd.",ex); }
        if(response.IsSuccessStatusCode)return response;
        using(response)
        {
            if(authenticated && response.StatusCode==HttpStatusCode.Unauthorized)
            {
                SessionService.Clear();
                throw new InvalidOperationException("Сеанс завершён. Войдите в аккаунт снова.");
            }
            string error=response.StatusCode switch {
                HttpStatusCode.BadRequest=>"Проверьте введённые данные.", HttpStatusCode.Forbidden=>"Недостаточно прав.",
                HttpStatusCode.Unauthorized=>"Неверная почта или пароль.", HttpStatusCode.Conflict=>"Данные изменились или уже существуют.",
                HttpStatusCode.TooManyRequests=>"Слишком много попыток. Попробуйте позже.",
                HttpStatusCode.NotFound=>"Запись не найдена.",_=>$"Ошибка сервера ({(int)response.StatusCode})."};
            try
            {
                using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
                if(json.RootElement.TryGetProperty("message",out var message) && message.ValueKind==JsonValueKind.String)
                    error=message.GetString() ?? error;
            }
            catch(JsonException) { }
            throw new InvalidOperationException(error);
        }
    }
    private async Task<T> Send<T>(HttpMethod method,string path,object? body=null,bool authenticated=true) where T:class
    {
        using var response=await Request(method,path,body,authenticated);
        return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("Пустой ответ сервера.");
    }
    private async Task SendEmpty(HttpMethod method,string path,object? body=null)
    {
        using var response=await Request(method,path,body,true);
    }
}
