using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Randevu.Domain;

namespace Randevu.Api.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db, IConfiguration config)
    {
        var email = config["Seed:AdminEmail"];
        var password = config["Seed:AdminPassword"];

        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || await db.Users.AnyAsync())
            return;

        var admin = new User { Email = email, FullName = "Yönetici", Role = UserRole.Admin };
        admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, password);
        db.Users.Add(admin);

        db.Services.AddRange(
            new ServiceItem { Name = "Saç kesimi", DurationMinutes = 30, Price = 400 },
            new ServiceItem { Name = "Saç boyama", DurationMinutes = 90, Price = 1500 });

        DayOfWeek[] weekdays = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];

        db.Staff.Add(new Staff
        {
            FullName = "Deniz Aksoy",
            WorkingHours = weekdays.SelectMany(day => new[]
            {
                new WorkingHours { Day = day, Start = new TimeOnly(9, 0), End = new TimeOnly(12, 0) },
                new WorkingHours { Day = day, Start = new TimeOnly(13, 0), End = new TimeOnly(18, 0) }
            }).ToList()
        });

        await db.SaveChangesAsync();
    }
}
