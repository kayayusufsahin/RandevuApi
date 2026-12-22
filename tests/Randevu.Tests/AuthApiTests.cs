using System.Net;
using System.Net.Http.Json;
using Randevu.Api;

namespace Randevu.Tests;

public sealed class AuthApiTests : IDisposable
{
    private readonly ApiFactory _factory = new();

    public void Dispose() => _factory.Dispose();

    [Fact]
    public async Task Same_email_cannot_register_twice()
    {
        await _factory.CustomerAsync("ayse@test.local");

        var response = await _factory.CreateClient().PostAsJsonAsync("api/auth/register",
            new RegisterRequest("AYSE@test.local", "Başka Biri", "uzun-sifre-2"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData(ApiFactory.AdminEmail, "yanlis-sifre")]
    [InlineData("yok@test.local", "yanlis-sifre")]
    public async Task Bad_credentials_get_the_same_answer(string email, string password)
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("api/auth/login", new LoginRequest(email, password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Short_passwords_are_rejected()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync("api/auth/register",
            new RegisterRequest("kisa@test.local", "Kısa Şifre", "123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }
}
