using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Randevu.Api.Auth;
using Randevu.Api.Data;
using Randevu.Domain;

namespace Randevu.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, TokenService tokens, IPasswordHasher<User> hasher) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<TokenResponse>> Register(RegisterRequest request)
    {
        var email = Normalize(request.Email);

        if (await db.Users.AnyAsync(u => u.Email == email))
            return Problem("Bu e-posta adresi zaten kayıtlı.", statusCode: StatusCodes.Status409Conflict);

        var user = new User { Email = email, FullName = request.FullName.Trim(), Role = UserRole.Customer };
        user.PasswordHash = hasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        return new TokenResponse(tokens.Create(user));
    }

    [HttpPost("login")]
    public async Task<ActionResult<TokenResponse>> Login(LoginRequest request)
    {
        var email = Normalize(request.Email);
        var user = await db.Users.SingleOrDefaultAsync(u => u.Email == email);

        // Hangi bilginin yanlış olduğunu söylemiyoruz, yoksa kayıtlı adresler tahmin edilebilir.
        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password) == PasswordVerificationResult.Failed)
            return Problem("E-posta veya şifre hatalı.", statusCode: StatusCodes.Status401Unauthorized);

        return new TokenResponse(tokens.Create(user));
    }

    private static string Normalize(string email) => email.Trim().ToLowerInvariant();
}
