using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VetAvailability> VetAvailabilities => Set<VetAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<Vaccination> Vaccinations => Set<Vaccination>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        // Hekim - uzmanlık ve hekim - hizmet çoka çok ilişkileri
        builder.Entity<Veterinarian>()
            .HasMany(v => v.Specialties)
            .WithMany(s => s.Veterinarians)
            .UsingEntity(j => j.ToTable("VeterinarianSpecialties"));

        builder.Entity<Veterinarian>()
            .HasMany(v => v.Services)
            .WithMany(s => s.Veterinarians)
            .UsingEntity(j => j.ToTable("VeterinarianServices"));

        // Bir kullanıcı en fazla bir hekim kaydına bağlı olabilir
        builder.Entity<Veterinarian>()
            .HasOne(v => v.User)
            .WithOne()
            .HasForeignKey<Veterinarian>(v => v.UserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.Entity<Veterinarian>()
            .HasIndex(v => v.UserId)
            .IsUnique();

        builder.Entity<VetAvailability>()
            .HasOne(a => a.Veterinarian)
            .WithMany(v => v.Availabilities)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Pet>()
            .HasOne(p => p.Owner)
            .WithMany(u => u.Pets)
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Vaccination>()
            .HasOne(v => v.Pet)
            .WithMany(p => p.Vaccinations)
            .HasForeignKey(v => v.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<Appointment>()
            .HasOne(a => a.Pet)
            .WithMany(p => p.Appointments)
            .HasForeignKey(a => a.PetId)
            .OnDelete(DeleteBehavior.Cascade);

        // Randevusu olan hekim veya hizmet silinemesin
        builder.Entity<Appointment>()
            .HasOne(a => a.Veterinarian)
            .WithMany(v => v.Appointments)
            .HasForeignKey(a => a.VeterinarianId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Appointment>()
            .HasOne(a => a.Service)
            .WithMany()
            .HasForeignKey(a => a.ServiceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Çakışma sorgusu hekim + tarih üzerinden çalışacak
        builder.Entity<Appointment>()
            .HasIndex(a => new { a.VeterinarianId, a.StartTime });
    }
}
