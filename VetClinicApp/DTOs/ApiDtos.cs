using System.ComponentModel.DataAnnotations;

namespace VetClinicApp.DTOs;

public sealed record ServiceDto(
    int Id,
    string Name,
    string? Description,
    int DurationMinutes,
    decimal Price);

public sealed record TimeSlotDto(
    DateTime StartDateTime,
    DateTime EndDateTime,
    string StartTime,
    string DisplayRange);

public sealed record VeterinarianAvailabilityDto(
    int VeterinarianId,
    string FullName,
    string? Title,
    IReadOnlyList<string> Specialties,
    bool IsWorkingOnDate,
    string WorkingHours,
    IReadOnlyList<TimeSlotDto> AvailableSlots);

public sealed record ServiceAvailabilityResponseDto(
    int ServiceId,
    string ServiceName,
    int DurationMinutes,
    decimal Price,
    DateOnly Date,
    string DayNameTr,
    IReadOnlyList<VeterinarianAvailabilityDto> Veterinarians);

public sealed record VaccinationDto(
    int Id,
    int PetId,
    string PetName,
    string VaccineName,
    DateOnly AdministeredDate,
    DateOnly? NextDoseDate,
    int? DaysUntilNextDose,
    string StatusLabel,
    string? VeterinarianName,
    string? Notes);

public sealed class CreateAppointmentRequestDto
{
    [Required(ErrorMessage = "Evcil hayvan ID zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan ID giriniz.")]
    public int PetId { get; init; }

    [Required(ErrorMessage = "Hizmet ID zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet ID giriniz.")]
    public int ServiceId { get; init; }

    [Required(ErrorMessage = "Veteriner hekim ID zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner hekim ID giriniz.")]
    public int VeterinarianId { get; init; }

    [Required(ErrorMessage = "Randevu başlangıç tarih ve saati zorunludur.")]
    public DateTime StartDateTime { get; init; }

    [StringLength(500, ErrorMessage = "Randevu notu en fazla 500 karakter olabilir.")]
    public string? OwnerNotes { get; init; }
}

public sealed record AppointmentResponseDto(
    int Id,
    int PetId,
    string PetName,
    int ServiceId,
    string ServiceName,
    int VeterinarianId,
    string VeterinarianName,
    DateTime StartDateTime,
    DateTime EndDateTime,
    int DurationMinutes,
    decimal Price,
    string Status,
    string? OwnerNotes,
    string? ExaminationNote);

public sealed record ServiceRevenueSummaryDto(
    int ServiceId,
    string ServiceName,
    int TotalAppointments,
    int CompletedCount,
    int ApprovedCount,
    int PendingCount,
    decimal RealizedRevenue,
    decimal ProjectedRevenue);

public sealed record VeterinarianWorkloadSummaryDto(
    int VeterinarianId,
    string FullName,
    string? Title,
    int TotalAppointments,
    int CompletedCount,
    int TotalMinutesBooked,
    decimal RealizedRevenue);

public sealed record ClinicAnalyticsReportDto(
    DateOnly? FromDate,
    DateOnly? ToDate,
    int TotalAppointments,
    int CompletedAppointments,
    int PendingAppointments,
    int ActivePetsCount,
    int UpcomingVaccinations30Days,
    decimal TotalRealizedRevenue,
    decimal TotalProjectedRevenue,
    IReadOnlyList<ServiceRevenueSummaryDto> RevenueByService,
    IReadOnlyList<VeterinarianWorkloadSummaryDto> WorkloadByVeterinarian);

public sealed class TokenLoginRequestDto
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    public string Password { get; init; } = string.Empty;
}

public sealed record TokenResponseDto(
    string AccessToken,
    string TokenType,
    DateTime ExpiresAtUtc,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);

public sealed record VeterinarianSummaryDto(
    int Id,
    string FullName,
    string? Title,
    string? Phone,
    bool IsActive,
    IReadOnlyList<string> Specialties,
    IReadOnlyList<string> Services,
    int WorkingDaysCount);

public sealed record VeterinarianScheduleDayDto(
    string DayNameTr,
    bool IsWorkingDay,
    string WorkingHours);

public sealed record VeterinarianDetailDto(
    int Id,
    string FullName,
    string? Title,
    string? Biography,
    string? Phone,
    bool IsActive,
    IReadOnlyList<string> Specialties,
    IReadOnlyList<string> Services,
    IReadOnlyList<VeterinarianScheduleDayDto> WeeklySchedule);
