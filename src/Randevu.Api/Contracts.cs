using System.ComponentModel.DataAnnotations;

namespace Randevu.Api;

public record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, StringLength(100, MinimumLength = 2)] string FullName,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public record LoginRequest([Required] string Email, [Required] string Password);

public record TokenResponse(string Token);

public record ServiceRequest(
    [Required, StringLength(100)] string Name,
    [Range(5, 480)] int DurationMinutes,
    [Range(0, 1_000_000)] decimal Price);

public record ShiftRequest(DayOfWeek Day, TimeOnly Start, TimeOnly End);

public record StaffRequest([Required, StringLength(100)] string FullName, [Required] List<ShiftRequest> WorkingHours);

public record StaffResponse(int Id, string FullName);

public record SlotResponse(DateTime Start, DateTime End);

public record BookRequest(int StaffId, int ServiceId, DateTime Start);

public record AppointmentResponse(int Id, string Service, string Staff, DateTime Start, DateTime End, string Status);
