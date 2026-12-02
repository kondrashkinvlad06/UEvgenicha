using System.ComponentModel.DataAnnotations;
namespace UEvgenicha.Api.Models;
public class ProductWriteRequest
{
    [Range(typeof(long), "1", "9223372036854775807")] public long CategoryId { get; set; }
    [Required, StringLength(150, MinimumLength=2)] public string Name { get; set; } = "";
    [StringLength(2000)] public string? Description { get; set; }
    [Range(typeof(decimal), "0.01", "9999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] public decimal Price { get; set; }
    [Range(0,1000000)] public int Stock { get; set; }
    [StringLength(250)] public string? ImageUrl { get; set; }
    public bool Active { get; set; } = true;
}
