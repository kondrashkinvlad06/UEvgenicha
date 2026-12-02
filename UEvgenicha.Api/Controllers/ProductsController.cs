
using Microsoft.AspNetCore.Mvc;
using UEvgenicha.Api.Data;
using UEvgenicha.Api.Models;
using Npgsql;

namespace UEvgenicha.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        private readonly Database _database;

        public ProductsController(Database database)
        {
            _database = database;
        }

        [HttpGet]
        public async Task<ActionResult<List<Product>>> GetProducts()
        {
            var products = new List<Product>();

            await using var connection =
                _database.GetConnection();

            await connection.OpenAsync();

            const string sql = @"
                SELECT id, category_id, name,
                       description, price, stock,
                       image_url, active
                FROM products
                WHERE active = TRUE
                ORDER BY id";

            await using var command =
                new NpgsqlCommand(sql, connection);

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                products.Add(new Product
                {
                    Id = reader.GetInt64(0),
                    CategoryId = reader.GetInt64(1),
                    Name = reader.GetString(2),
                    Description = reader.IsDBNull(3)
                        ? null : reader.GetString(3),
                    Price = reader.GetDecimal(4),
                    Stock = reader.GetInt32(5),
                    ImageUrl = reader.IsDBNull(6)
                        ? null : reader.GetString(6),
                    Active = reader.GetBoolean(7)
                });
            }

            return Ok(products);
        }
    }
}
