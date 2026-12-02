namespace UEvgenicha.Practice;
public static class Algorithms
{
    public static long Factorial(int n) { if(n is < 0 or > 20) throw new ArgumentOutOfRangeException(nameof(n)); return n<=1 ? 1 : n*Factorial(n-1); }
}
public readonly record struct Money(decimal Amount) { public static Money operator +(Money a,Money b)=>new(a.Amount+b.Amount); }
public interface ITotal { decimal Total(); }
[AttributeUsage(AttributeTargets.Class)] public sealed class ModuleAttribute(string name):Attribute { public string Name { get; }=name; }
[Module("Корзина — учебный пример")]
public sealed class Basket:ITotal
{
    readonly List<Money> items=new();
    public event EventHandler? Changed;
    public int ChangeCount {get;private set;}
    public Money this[int index]=>items[index];
    public void Add(Money money){items.Add(money);ChangeCount++;Changed?.Invoke(this,EventArgs.Empty);}
    public decimal Total()=>items.Sum(x=>x.Amount);
}
