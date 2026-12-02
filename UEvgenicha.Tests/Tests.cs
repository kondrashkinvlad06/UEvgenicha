using Microsoft.VisualStudio.TestTools.UnitTesting;
using UEvgenicha.Mobile.Models;
using UEvgenicha.Mobile.Services;
using UEvgenicha.Practice;
namespace UEvgenicha.Tests;
[TestClass, DoNotParallelize]
public class CartTests
{
    readonly CartService cart=CartService.Instance;
    [TestInitialize] public void Reset()=>cart.Clear();
    static Product P(long id=1,decimal price=350,int stock=2,bool active=true)=>new(){Id=id,Price=price,Stock=stock,Active=active};
    [TestMethod] public void Total(){cart.AddProduct(P());cart.AddProduct(P(2,1290));Assert.AreEqual(1640m,cart.TotalPrice);Assert.AreEqual(2,cart.TotalQuantity);}
    [TestMethod] public void StockLimit(){Assert.IsTrue(cart.AddProduct(P()));Assert.IsTrue(cart.AddProduct(P()));Assert.IsFalse(cart.AddProduct(P()));Assert.AreEqual(2,cart.TotalQuantity);}
    [TestMethod] public void EmptyStock()=>Assert.IsFalse(cart.AddProduct(P(stock:0)));
    [TestMethod] public void Inactive()=>Assert.IsFalse(cart.AddProduct(P(active:false)));
    [TestMethod] public void MinusRemoves(){cart.AddProduct(P());cart.DecreaseQuantity(1);Assert.AreEqual(0,cart.Items.Count);}
    [TestMethod] public void Remove(){cart.AddProduct(P());cart.AddProduct(P(2));cart.RemoveProduct(1);Assert.AreEqual(2L,cart.Items.Single().Product.Id);}
    [TestMethod] public void Clear(){cart.AddProduct(P());cart.Clear();Assert.AreEqual(0m,cart.TotalPrice);}
    [TestMethod] public void SyncPrice(){cart.AddProduct(P());cart.SyncProducts(new[]{P(price:400)});Assert.AreEqual(400m,cart.TotalPrice);}
    [TestMethod] public void SyncMissing(){cart.AddProduct(P());cart.SyncProducts(Array.Empty<Product>());Assert.IsFalse(cart.Items.Single().Product.Active);}
    [TestMethod] public void Factorial()=>Assert.AreEqual(120L,Algorithms.Factorial(5));
    [TestMethod] public void InvalidFactorial()=>Assert.ThrowsException<ArgumentOutOfRangeException>(()=>Algorithms.Factorial(-1));
    [TestMethod] public void MoneyAddition()=>Assert.AreEqual(1640m,(new Money(350)+new Money(1290)).Amount);
    [TestMethod] public void IndexAndEvent(){var b=new Basket();int count=0;b.Changed+=(_,_)=>count++;b.Add(new Money(5));Assert.AreEqual(5m,b[0].Amount);Assert.AreEqual(1,count);}
}
