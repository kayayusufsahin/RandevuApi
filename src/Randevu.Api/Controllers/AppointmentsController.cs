using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Randevu.Api.Auth;
using Randevu.Api.Data;
using Randevu.Domain;

namespace Randevu.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/appointments")]
public class AppointmentsController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    private static readonly TimeSpan CancelLimit = TimeSpan.FromHours(2);

    private DateTime Now => clock.GetLocalNow().DateTime;

    [HttpGet]
    public Task<List<AppointmentResponse>> Mine()
    {
        var userId = User.UserId();
        return Project(db.Appointments.Where(a => a.CustomerId == userId)).ToListAsync();
    }

    [HttpGet("all")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public Task<List<AppointmentResponse>> All([FromQuery] DateOnly date)
    {
        var from = date.ToDateTime(TimeOnly.MinValue);
        var to = from.AddDays(1);
        return Project(db.Appointments.Where(a => a.Start >= from && a.Start < to)).ToListAsync();
    }

    [HttpPost]
    public async Task<ActionResult<AppointmentResponse>> Book(BookRequest request)
    {
        // Müsaitlik kontrolü ile kayıt aynı transaction içinde. Aksi halde aynı anda gelen
        // iki istek de saati boş görüp iki randevu oluşturabilirdi.
        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);

        var staff = await db.Staff.Include(s => s.WorkingHours).SingleOrDefaultAsync(s => s.Id == request.StaffId);
        var service = await db.Services.FindAsync(request.ServiceId);
        if (staff is null || service is null)
            return NotFound();

        var date = DateOnly.FromDateTime(request.Start);
        var busy = await db.BusyRangesAsync(staff.Id, date);
        var free = SlotCalculator.FreeSlots(date, service.DurationMinutes, staff.WorkingHours, busy, Now);

        if (!free.Any(s => s.Start == request.Start))
            return Problem("Seçilen saat uygun değil.", statusCode: StatusCodes.Status409Conflict);

        var appointment = new Appointment
        {
            CustomerId = User.UserId(),
            StaffId = staff.Id,
            ServiceItemId = service.Id,
            Start = request.Start,
            End = request.Start.AddMinutes(service.DurationMinutes),
            Status = AppointmentStatus.Booked
        };
        db.Appointments.Add(appointment);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();

        return Created($"api/appointments/{appointment.Id}", new AppointmentResponse(
            appointment.Id, service.Name, staff.FullName, appointment.Start, appointment.End, appointment.Status.ToString()));
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Cancel(int id)
    {
        var appointment = await db.Appointments.FindAsync(id);
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));

        // Başkasının randevusu için de 404: kaydın var olduğunu belli etmiyoruz.
        if (appointment is null || (!isAdmin && appointment.CustomerId != User.UserId()))
            return NotFound();

        if (appointment.Status == AppointmentStatus.Cancelled)
            return NoContent();

        if (!isAdmin && appointment.Start - Now < CancelLimit)
            return Problem("Randevuya 2 saatten az kaldığı için iptal edilemez.", statusCode: StatusCodes.Status409Conflict);

        appointment.Status = AppointmentStatus.Cancelled;
        await db.SaveChangesAsync();
        return NoContent();
    }

    private static IQueryable<AppointmentResponse> Project(IQueryable<Appointment> query) =>
        query.OrderBy(a => a.Start).Select(a => new AppointmentResponse(
            a.Id, a.ServiceItem!.Name, a.Staff!.FullName, a.Start, a.End, a.Status.ToString()));
}
