using Microsoft.EntityFrameworkCore;
using Randevu.Domain;

namespace Randevu.Api.Data;

public static class AppointmentQueries
{
    public static async Task<List<TimeRange>> BusyRangesAsync(this AppDbContext db, int staffId, DateOnly date)
    {
        var dayStart = date.ToDateTime(TimeOnly.MinValue);
        var dayEnd = dayStart.AddDays(1);

        return await db.Appointments
            .Where(a => a.StaffId == staffId
                        && a.Status == AppointmentStatus.Booked
                        && a.Start < dayEnd && a.End > dayStart)
            .Select(a => new TimeRange(a.Start, a.End))
            .ToListAsync();
    }
}
