
using Microsoft.AspNetCore.Mvc;
using UEvgenicha.Api.Data;
using UEvgenicha.Api.Models;
using Npgsql;

namespace UEvgenicha.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CategoriesController : ControllerBase
    {
        private readonly Database _database;

        public CategoriesController(Database database)
        {
            _database = database;
        }

        [HttpGet]
        public async Task<ActionResult<List<Category>>> GetCategories()
        {
            var categories = new List<Category>();

            await using var connection =
                _database.GetConnection();

            await connection.OpenAsync();

            const string sql =
                "SELECT id, name FROM categories ORDER BY id";

            await using var command =
                new NpgsqlCommand(sql, connection);

            await using var reader =
                await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                categories.Add(new Category
                {
                    Id = reader.GetInt64(0),
                    Name = reader.GetString(1)
                });
            }

            return Ok(categories);
        }
    }
}
