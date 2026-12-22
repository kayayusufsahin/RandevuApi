namespace Randevu.Domain;

public enum UserRole { Customer, Admin }

public enum AppointmentStatus { Booked, Cancelled }

public class User
{
    public int Id { get; set; }
    public required string Email { get; set; }
    public required string FullName { get; set; }
    public string PasswordHash { get; set; } = "";
    public UserRole Role { get; set; }
}

public class ServiceItem
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public int DurationMinutes { get; set; }
    public decimal Price { get; set; }
}

public class Staff
{
    public int Id { get; set; }
    public required string FullName { get; set; }
    public List<WorkingHours> WorkingHours { get; set; } = [];
}

public class WorkingHours
{
    public int Id { get; set; }
    public int StaffId { get; set; }
    public DayOfWeek Day { get; set; }
    public TimeOnly Start { get; set; }
    public TimeOnly End { get; set; }
}

public class Appointment
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public User? Customer { get; set; }
    public int StaffId { get; set; }
    public Staff? Staff { get; set; }
    public int ServiceItemId { get; set; }
    public ServiceItem? ServiceItem { get; set; }
    public DateTime Start { get; set; }
    public DateTime End { get; set; }
    public AppointmentStatus Status { get; set; }
}
