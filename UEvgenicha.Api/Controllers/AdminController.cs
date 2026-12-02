using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using NpgsqlTypes;
using UEvgenicha.Api.Data;
using UEvgenicha.Api.Models;

namespace UEvgenicha.Api.Controllers;

[ApiController]
[Authorize(Roles="seller,owner")]
[Route("api/admin")]
public class AdminController(Database database, IWebHostEnvironment environment) : ControllerBase
{
    [HttpGet("products")]
    public async Task<ActionResult<List<Product>>> GetProducts()
    {
        var result = new List<Product>();
        await using var connection = database.GetConnection();
        await connection.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id,category_id,name,description,price,stock,image_url,active FROM products ORDER BY id", connection);
        await using var reader = await cmd.ExecuteReaderAsync();
        while(await reader.ReadAsync()) result.Add(new Product {
            Id=reader.GetInt64(0), CategoryId=reader.GetInt64(1), Name=reader.GetString(2),
            Description=reader.IsDBNull(3)?null:reader.GetString(3), Price=reader.GetDecimal(4), Stock=reader.GetInt32(5),
            ImageUrl=reader.IsDBNull(6)?null:reader.GetString(6), Active=reader.GetBoolean(7) });
        return Ok(result);
    }

    [HttpGet("images")]
    public IActionResult Images()
    {
        var path = Path.Combine(environment.WebRootPath, "images");
        return Ok(Directory.Exists(path) ? Directory.GetFiles(path)
            .Where(x => new[]{".jpg",".jpeg",".png"}.Contains(Path.GetExtension(x).ToLowerInvariant()))
            .Select(x => "/images/"+Path.GetFileName(x)).OrderBy(x=>x).ToArray() : Array.Empty<string>());
    }

    [HttpPost("products")]
    public Task<IActionResult> Add(ProductWriteRequest request) => Save(null,request);

    [HttpPut("products/{id:long}")]
    public Task<IActionResult> Edit(long id, ProductWriteRequest request) => Save(id,request);

    private async Task<IActionResult> Save(long? id, ProductWriteRequest request)
    {
        if (request.Name.Trim().Length<2) return BadRequest(new { message="Название слишком короткое." });
        if (decimal.Round(request.Price,2)!=request.Price) return BadRequest(new { message="Цена должна содержать не более двух знаков после запятой." });
        string? image = string.IsNullOrWhiteSpace(request.ImageUrl) ? null : request.ImageUrl.Trim();
        if (image != null && (!Regex.IsMatch(image,@"^/images/[a-zA-Z0-9_-]+\.(jpg|jpeg|png)$",RegexOptions.IgnoreCase)
            || !System.IO.File.Exists(Path.Combine(environment.WebRootPath,image.TrimStart('/')))))
            return BadRequest(new {message="Выберите существующее изображение из списка."});
        await using var connection = database.GetConnection();
        await connection.OpenAsync();
        string sql = id.HasValue ? @"UPDATE products SET category_id=@category, name=@name, description=@description,
            price=@price,stock=@stock,image_url=@image,active=@active WHERE id=@id RETURNING id" :
            @"INSERT INTO products(category_id,name,description,price,stock,image_url,active)
              VALUES(@category,@name,@description,@price,@stock,@image,@active) RETURNING id";
        await using var cmd = new NpgsqlCommand(sql,connection);
        cmd.Parameters.AddWithValue("category",request.CategoryId);
        cmd.Parameters.AddWithValue("name",request.Name.Trim());
        cmd.Parameters.AddWithValue("description",NpgsqlDbType.Text,(object?)request.Description?.Trim() ?? DBNull.Value);
        cmd.Parameters.AddWithValue("price",request.Price);
        cmd.Parameters.AddWithValue("stock",request.Stock);
        cmd.Parameters.AddWithValue("image",NpgsqlDbType.Text,(object?)image ?? DBNull.Value);
        cmd.Parameters.AddWithValue("active",request.Active);
        if(id.HasValue)cmd.Parameters.AddWithValue("id",id.Value);
        try
        {
            var saved = await cmd.ExecuteScalarAsync();
            return saved is null ? NotFound(new {message="Товар не найден."}) : Ok(new {id=(long)saved});
        }
        catch(PostgresException ex) when(ex.SqlState=="23503") { return BadRequest(new {message="Категория не существует."}); }
    }

    [HttpDelete("products/{id:long}")]
    public async Task<IActionResult> Delete(long id)
    {
        await using var connection = database.GetConnection();
        await connection.OpenAsync();
        // Товары с историей продаж нельзя удалять физически: скрываем их из каталога.
        try
        {
            await using var cmd = new NpgsqlCommand("DELETE FROM products WHERE id=@id",connection);
            cmd.Parameters.AddWithValue("id",id);
            if(await cmd.ExecuteNonQueryAsync()==0) return NotFound(new {message="Товар не найден."});
            return Ok(new {message="Товар удалён."});
        }
        catch(PostgresException ex) when(ex.SqlState=="23503")
        {
            await using var cmd = new NpgsqlCommand("UPDATE products SET active=false WHERE id=@id",connection);
            cmd.Parameters.AddWithValue("id",id);
            await cmd.ExecuteNonQueryAsync();
            return Ok(new {message="Товар скрыт из каталога: сохранена история заказов."});
        }
    }

    [Authorize(Roles="owner")]
    [HttpGet("statistics")]
    public async Task<IActionResult> Statistics([FromQuery]int year,[FromQuery]int month)
    {
        if(year<2000 || year>2099 || month<1 || month>12) return BadRequest(new {message="Некорректный период."});
        // Границы месяца по местному времени магазина (UTC+5).
        var start=new DateTimeOffset(year,month,1,0,0,0,TimeSpan.FromHours(5)).UtcDateTime;
        var end=new DateTimeOffset(year,month,1,0,0,0,TimeSpan.FromHours(5)).AddMonths(1).UtcDateTime;
        await using var connection=database.GetConnection();
        await connection.OpenAsync();
        await using var cmd=new NpgsqlCommand(@"SELECT count(DISTINCT o.id), COALESCE(sum(i.quantity),0),
            COALESCE(sum(i.quantity*i.unit_price),0) FROM orders o JOIN order_items i ON i.order_id=o.id
            WHERE o.status='completed' AND o.created_at>=@start AND o.created_at<@end",connection);
        cmd.Parameters.AddWithValue("start",start); cmd.Parameters.AddWithValue("end",end);
        await using var reader=await cmd.ExecuteReaderAsync();
        await reader.ReadAsync();
        return Ok(new {year,month,orders=reader.GetInt64(0),quantity=reader.GetInt64(1),revenue=reader.GetDecimal(2)});
    }
}
