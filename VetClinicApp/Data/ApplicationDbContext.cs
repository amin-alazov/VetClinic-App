using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetClinicApp.Entities;

namespace VetClinicApp.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<ClinicSettings> ClinicSettings => Set<ClinicSettings>();
    public DbSet<Service> Services => Set<Service>();
    public DbSet<Specialty> Specialties => Set<Specialty>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianSpecialty> VeterinarianSpecialties => Set<VeterinarianSpecialty>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Service>(entity =>
        {
            entity.Property(s => s.Price).HasPrecision(18, 2);
            entity.HasIndex(s => s.Name);
        });

        builder.Entity<Specialty>(entity =>
        {
            entity.HasIndex(s => s.Name).IsUnique();
        });

        builder.Entity<Veterinarian>(entity =>
        {
            entity.HasIndex(v => v.UserId).IsUnique();

            entity.HasOne(v => v.User)
                .WithOne(u => u.VeterinarianProfile)
                .HasForeignKey<Veterinarian>(v => v.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VeterinarianSpecialty>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.SpecialtyId });

            entity.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianSpecialties)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.Specialty)
                .WithMany(s => s.VeterinarianSpecialties)
                .HasForeignKey(vs => vs.SpecialtyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VeterinarianService>(entity =>
        {
            entity.HasKey(vs => new { vs.VeterinarianId, vs.ServiceId });

            entity.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianServices)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vs => vs.Service)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(vs => vs.ServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VeterinarianAvailability>(entity =>
        {
            entity.HasIndex(va => new { va.VeterinarianId, va.DayOfWeek }).IsUnique();

            entity.HasOne(va => va.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(va => va.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<Pet>(entity =>
        {
            entity.Property(p => p.WeightKg).HasPrecision(6, 2);
            entity.HasIndex(p => p.OwnerId);

            entity.HasOne(p => p.Owner)
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VaccinationRecord>(entity =>
        {
            entity.HasIndex(vr => new { vr.PetId, vr.NextDoseDate });

            entity.HasOne(vr => vr.Pet)
                .WithMany(p => p.VaccinationRecords)
                .HasForeignKey(vr => vr.PetId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(vr => vr.Veterinarian)
                .WithMany(v => v.RecordedVaccinations)
                .HasForeignKey(vr => vr.VeterinarianId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Appointment>(entity =>
        {
            entity.Property(a => a.Price).HasPrecision(18, 2);

            entity.Property(a => a.Status)
                .HasConversion<string>()
                .HasMaxLength(30);

            entity.Property(a => a.StartDateTime)
                .HasColumnType("timestamp without time zone");

            entity.Property(a => a.EndDateTime)
                .HasColumnType("timestamp without time zone");

            entity.Property(a => a.CreatedAt)
                .HasColumnType("timestamp with time zone");

            entity.Property(a => a.UpdatedAt)
                .HasColumnType("timestamp with time zone");

            entity.HasIndex(a => new { a.VeterinarianId, a.StartDateTime, a.EndDateTime });
            entity.HasIndex(a => new { a.PetId, a.StartDateTime });

            entity.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(a => a.Service)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ServiceId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
