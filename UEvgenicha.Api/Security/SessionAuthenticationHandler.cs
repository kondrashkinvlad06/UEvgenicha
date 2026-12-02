using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Npgsql;
using UEvgenicha.Api.Data;

namespace UEvgenicha.Api.Security;

public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger, UrlEncoder encoder,
    SessionStore sessions, Database database)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "ShopBearer";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        var header = Request.Headers.Authorization.ToString();
        if (!header.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return AuthenticateResult.NoResult();
        if (!Request.IsHttps) return AuthenticateResult.Fail("HTTPS required");
        var token = header[7..].Trim();
        var session = sessions.Find(token);
        if (session is null) return AuthenticateResult.Fail("Session expired");

        // Роль читается из БД при каждом защищённом запросе.
        await using var connection = database.GetConnection();
        await connection.OpenAsync(Context.RequestAborted);
        await using var cmd = new NpgsqlCommand("SELECT name, email, role FROM users WHERE id=@id", connection);
        cmd.Parameters.AddWithValue("id", session.UserId);
        await using var reader = await cmd.ExecuteReaderAsync(Context.RequestAborted);
        if (!await reader.ReadAsync(Context.RequestAborted)) return AuthenticateResult.Fail("User not found");
        var identity = new ClaimsIdentity(new[] {
            new Claim(ClaimTypes.NameIdentifier, session.UserId.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            new Claim(ClaimTypes.Name, reader.GetString(0)),
            new Claim(ClaimTypes.Email, reader.GetString(1)),
            new Claim(ClaimTypes.Role, reader.GetString(2))
        }, SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}
