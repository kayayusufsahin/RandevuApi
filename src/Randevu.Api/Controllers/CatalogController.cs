using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Randevu.Api.Data;
using Randevu.Domain;

namespace Randevu.Api.Controllers;

[ApiController]
[Route("api")]
public class CatalogController(AppDbContext db, TimeProvider clock) : ControllerBase
{
    [HttpGet("services")]
    public Task<List<ServiceItem>> Services() =>
        db.Services.AsNoTracking().OrderBy(s => s.Name).ToListAsync();

    [HttpPost("services")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<ServiceItem>> AddService(ServiceRequest request)
    {
        var service = new ServiceItem
        {
            Name = request.Name.Trim(),
            DurationMinutes = request.DurationMinutes,
            Price = request.Price
        };
        db.Services.Add(service);
        await db.SaveChangesAsync();
        return Created($"api/services/{service.Id}", service);
    }

    [HttpGet("staff")]
    public Task<List<StaffResponse>> Staff() =>
        db.Staff.AsNoTracking().OrderBy(s => s.FullName).Select(s => new StaffResponse(s.Id, s.FullName)).ToListAsync();

    [HttpPost("staff")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    public async Task<ActionResult<StaffResponse>> AddStaff(StaffRequest request)
    {
        if (request.WorkingHours.Any(w => w.Start >= w.End))
            return Problem("Mesai bitişi başlangıcından sonra olmalı.", statusCode: StatusCodes.Status400BadRequest);

        var staff = new Staff
        {
            FullName = request.FullName.Trim(),
            WorkingHours = request.WorkingHours
                .Select(w => new WorkingHours { Day = w.Day, Start = w.Start, End = w.End }).ToList()
        };
        db.Staff.Add(staff);
        await db.SaveChangesAsync();
        return Created($"api/staff/{staff.Id}", new StaffResponse(staff.Id, staff.FullName));
    }

    [HttpGet("staff/{staffId:int}/slots")]
    public async Task<ActionResult<List<SlotResponse>>> Slots(int staffId, [FromQuery] int serviceId, [FromQuery] DateOnly date)
    {
        var staff = await db.Staff.AsNoTracking().Include(s => s.WorkingHours).SingleOrDefaultAsync(s => s.Id == staffId);
        var service = await db.Services.FindAsync(serviceId);
        if (staff is null || service is null)
            return NotFound();

        var busy = await db.BusyRangesAsync(staffId, date);

        return SlotCalculator
            .FreeSlots(date, service.DurationMinutes, staff.WorkingHours, busy, clock.GetLocalNow().DateTime)
            .Select(s => new SlotResponse(s.Start, s.End))
            .ToList();
    }
}
