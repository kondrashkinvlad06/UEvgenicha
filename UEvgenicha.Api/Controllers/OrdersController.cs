using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;
using System.Security.Claims;
using UEvgenicha.Api.Data;
using UEvgenicha.Api.Models;

namespace UEvgenicha.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class OrdersController(Database database) : ControllerBase
{
    private long CurrentUserId => long.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private bool Staff => User.IsInRole("seller") || User.IsInRole("owner");

    [HttpPost]
    [Authorize(Roles = "customer")]
    public async Task<IActionResult> Create(CreateOrderRequest request)
    {
        if (request.Items.Any(x => x == null) || request.Items.Select(x => x.ProductId).Distinct().Count() != request.Items.Count)
            return BadRequest(new { message = "Повторяющиеся или некорректные позиции." });
        await using var connection = database.GetConnection();
        await connection.OpenAsync();
        await using var tx = await connection.BeginTransactionAsync();
        decimal total = 0;
        // Блокируем товары в одном порядке, чтобы избежать одновременного списания одних остатков.
        foreach (var item in request.Items.OrderBy(x => x.ProductId))
        {
            await using var check = new NpgsqlCommand(
                "SELECT name, price, stock, active FROM products WHERE id=@id FOR UPDATE", connection, tx);
            check.Parameters.AddWithValue("id", item.ProductId);
            await using var reader = await check.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return Conflict(new { message = "Товар больше не доступен." });
            string name = reader.GetString(0);
            decimal price = reader.GetDecimal(1);
            int stock = reader.GetInt32(2);
            bool active = reader.GetBoolean(3);
            if (!active || stock < item.Quantity) return Conflict(new { message = $"Недостаточно товара: {name}." });
            if (price != item.UnitPrice) return Conflict(new { message = $"Цена товара «{name}» изменилась. Обновите каталог и корзину." });
            total += price * item.Quantity;
        }
        await using var order = new NpgsqlCommand("INSERT INTO orders(user_id) VALUES (@user) RETURNING id", connection, tx);
        order.Parameters.AddWithValue("user", CurrentUserId);
        long orderId = (long)(await order.ExecuteScalarAsync())!;
        foreach (var item in request.Items.OrderBy(x => x.ProductId))
        {
            await using var insert = new NpgsqlCommand(@"INSERT INTO order_items(order_id, product_id, quantity, unit_price)
                VALUES (@order, @product, @quantity, @price)", connection, tx);
            insert.Parameters.AddWithValue("order", orderId);
            insert.Parameters.AddWithValue("product", item.ProductId);
            insert.Parameters.AddWithValue("quantity", item.Quantity);
            insert.Parameters.AddWithValue("price", item.UnitPrice);
            await insert.ExecuteNonQueryAsync();
            await using var update = new NpgsqlCommand("UPDATE products SET stock=stock-@quantity WHERE id=@id", connection, tx);
            update.Parameters.AddWithValue("quantity", item.Quantity);
            update.Parameters.AddWithValue("id", item.ProductId);
            await update.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
        return Ok(new { id = orderId, total, status = "new" });
    }

    [HttpGet("mine")]
    public async Task<ActionResult<List<OrderInfo>>> Mine() => Ok(await ReadOrders(CurrentUserId));

    [Authorize(Roles = "owner,seller")]
    [HttpGet("all")]
    public async Task<ActionResult<List<OrderInfo>>> All() => Ok(await ReadOrders(null));

    private async Task<List<OrderInfo>> ReadOrders(long? userId)
    {
        var result = new Dictionary<long, OrderInfo>();
        await using var connection = database.GetConnection();
        await connection.OpenAsync();
        string sql = @"SELECT o.id, o.user_id, u.name, u.email, o.created_at, o.status,
            p.id, p.name, i.quantity, i.unit_price FROM orders o
            JOIN users u ON u.id=o.user_id LEFT JOIN order_items i ON i.order_id=o.id
            LEFT JOIN products p ON p.id=i.product_id " +
            (userId.HasValue ? "WHERE o.user_id=@user " : "") + "ORDER BY o.created_at DESC, o.id DESC, i.id";
        await using var cmd = new NpgsqlCommand(sql, connection);
        if (userId.HasValue) cmd.Parameters.AddWithValue("user", userId.Value);
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            long id = reader.GetInt64(0);
            if (!result.TryGetValue(id, out var item))
            {
                item = new OrderInfo { Id=id, UserId=reader.GetInt64(1), CustomerName=reader.GetString(2),
                    CustomerEmail=reader.GetString(3), CreatedAt=reader.GetDateTime(4), Status=reader.GetString(5) };
                result.Add(id, item);
            }
            if (!reader.IsDBNull(6)) item.Items.Add(new OrderLineInfo { ProductId=reader.GetInt64(6),
                Name=reader.GetString(7), Quantity=reader.GetInt32(8), UnitPrice=reader.GetDecimal(9) });
        }
        return result.Values.ToList();
    }

    [HttpPut("{id:long}/status")]
    public async Task<IActionResult> ChangeStatus(long id, OrderStatusRequest request)
    {
        await using var connection = database.GetConnection();
        await connection.OpenAsync();
        await using var tx = await connection.BeginTransactionAsync();
        string current;
        long userId;
        await using (var find = new NpgsqlCommand("SELECT user_id,status FROM orders WHERE id=@id FOR UPDATE", connection, tx))
        {
            find.Parameters.AddWithValue("id", id);
            await using var reader = await find.ExecuteReaderAsync();
            if (!await reader.ReadAsync()) return NotFound(new { message = "Заказ не найден." });
            userId = reader.GetInt64(0);
            current = reader.GetString(1);
        }
        if (!Staff && userId != CurrentUserId) return NotFound();
        string next = request.Status;
        bool allowed = Staff ? (current == "new" && (next == "ready" || next == "cancelled")) ||
            (current == "ready" && (next == "completed" || next == "cancelled")) :
            current == "new" && next == "cancelled";
        if (!allowed) return BadRequest(new { message = "Недопустимое изменение статуса." });
        if (next == "cancelled")
        {
            var lines = new List<(long Id, int Quantity)>();
            await using (var cmd = new NpgsqlCommand("SELECT product_id,quantity FROM order_items WHERE order_id=@id ORDER BY product_id", connection, tx))
            {
                cmd.Parameters.AddWithValue("id", id);
                await using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync()) lines.Add((reader.GetInt64(0), reader.GetInt32(1)));
            }
            foreach (var line in lines)
            {
                await using var restore = new NpgsqlCommand("UPDATE products SET stock=stock+@q WHERE id=@id", connection, tx);
                restore.Parameters.AddWithValue("q", line.Quantity);
                restore.Parameters.AddWithValue("id", line.Id);
                await restore.ExecuteNonQueryAsync();
            }
        }
        await using var update = new NpgsqlCommand("UPDATE orders SET status=@status WHERE id=@id", connection, tx);
        update.Parameters.AddWithValue("status", next);
        update.Parameters.AddWithValue("id", id);
        await update.ExecuteNonQueryAsync();
        await tx.CommitAsync();
        return NoContent();
    }
}
