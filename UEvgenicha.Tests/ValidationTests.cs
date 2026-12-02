using Microsoft.VisualStudio.TestTools.UnitTesting;
using System.ComponentModel.DataAnnotations;
using UEvgenicha.Api.Models;
namespace UEvgenicha.Tests;
[TestClass] public class ValidationTests
{
    static bool Valid(object model)=>Validator.TryValidateObject(model,new ValidationContext(model),new List<ValidationResult>(),true);
    [TestMethod] public void BadEmail()=>Assert.IsFalse(Valid(new RegisterRequest{Name="Demo",Email="bad",Password="Example123"}));
    [TestMethod] public void ShortPassword()=>Assert.IsFalse(Valid(new RegisterRequest{Name="Demo",Email="demo@example.com",Password="123"}));
    [TestMethod] public void EmptyName()=>Assert.IsFalse(Valid(new RegisterRequest{Email="demo@example.com",Password="Example123"}));
    [TestMethod] public void ValidRegistration()=>Assert.IsTrue(Valid(new RegisterRequest{Name="Demo",Email="demo@example.com",Password="Example123"}));
    [TestMethod] public void NegativePrice()=>Assert.IsFalse(Valid(new ProductWriteRequest{CategoryId=1,Name="Demo",Price=-1,Stock=1}));
    [TestMethod] public void NegativeStock()=>Assert.IsFalse(Valid(new ProductWriteRequest{CategoryId=1,Name="Demo",Price=100,Stock=-1}));
    [TestMethod] public void ValidProduct()=>Assert.IsTrue(Valid(new ProductWriteRequest{CategoryId=1,Name="Demo",Price=100,Stock=0}));
}
