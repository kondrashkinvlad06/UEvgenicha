using UEvgenicha.Mobile.Models;
namespace UEvgenicha.Mobile.Services;

// Токен хранится только до закрытия приложения. Пароль здесь не хранится.
public static class SessionService
{
    public static Account? Current { get; private set; }
    public static void Set(Account account) => Current = account;
    public static void Clear() => Current = null;
}
