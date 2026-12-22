using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Randevu.Api;

namespace Randevu.Tests;

public class FixedClock(DateTime now) : TimeProvider
{
    public DateTime Now { get; set; } = now;
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    public override DateTimeOffset GetUtcNow() => new(Now, TimeSpan.Zero);
}

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public const string AdminEmail = "admin@test.local";
    public const string AdminPassword = "Test-sifresi-1";

    private readonly string _dbPath = Path.Combine(Path.GetTempPath(), $"randevu-{Guid.NewGuid():N}.db");

    // Pazartesi 08:00, mesai başlamadan önce.
    public FixedClock Clock { get; } = new(new DateTime(2030, 1, 7, 8, 0, 0));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Default", $"Data Source={_dbPath}");
        builder.UseSetting("Jwt:Key", "sadece-testlerde-kullanilan-uzun-anahtar-0001");
        builder.UseSetting("Seed:AdminEmail", AdminEmail);
        builder.UseSetting("Seed:AdminPassword", AdminPassword);
        builder.ConfigureTestServices(s => s.AddSingleton<TimeProvider>(Clock));
    }

    public async Task<HttpClient> CustomerAsync(string email)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("api/auth/register", new RegisterRequest(email, "Test Müşteri", "uzun-sifre-1"));
        return await WithTokenAsync(client, response);
    }

    public async Task<HttpClient> AdminAsync()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("api/auth/login", new LoginRequest(AdminEmail, AdminPassword));
        return await WithTokenAsync(client, response);
    }

    private static async Task<HttpClient> WithTokenAsync(HttpClient client, HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<TokenResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", body!.Token);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing) return;
        SqliteConnection.ClearAllPools();
        File.Delete(_dbPath);
    }
}
