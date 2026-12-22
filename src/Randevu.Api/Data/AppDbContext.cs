using Microsoft.EntityFrameworkCore;
using Randevu.Domain;

namespace Randevu.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();
    public DbSet<ServiceItem> Services => Set<ServiceItem>();
    public DbSet<Staff> Staff => Set<Staff>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>().HasIndex(u => u.Email).IsUnique();
        modelBuilder.Entity<Appointment>().HasIndex(a => new { a.StaffId, a.Start });
        modelBuilder.Entity<Appointment>().Property(a => a.Status).HasConversion<string>();
        modelBuilder.Entity<User>().Property(u => u.Role).HasConversion<string>();

        // Geçmiş randevular kaybolmasın diye hizmet ve personel silinince randevu silinmez.
        modelBuilder.Entity<Appointment>().HasOne(a => a.Staff).WithMany().OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Appointment>().HasOne(a => a.ServiceItem).WithMany().OnDelete(DeleteBehavior.Restrict);
    }
}
