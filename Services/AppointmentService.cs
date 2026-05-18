using HospitalAPI.Data;
using HospitalAPI.DTOs;
using HospitalAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalAPI.Services
{
    public class AppointmentService : IAppointmentService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<AppointmentService> _logger;

        public AppointmentService(AppDbContext context, ILogger<AppointmentService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<AppointmentResponseDto?> CreateAppointmentAsync(int patientId, CreateAppointmentDto dto)
        {
            // Validate patient exists
            var patient = await _context.Users.FindAsync(patientId);
            if (patient == null || patient.Role != "Patient")
                throw new Exception("Invalid patient");

            // Validate doctor exists
            var doctor = await _context.Users.FindAsync(dto.DoctorId);
            if (doctor == null || doctor.Role != "Doctor")
                throw new Exception("Invalid doctor");

            // Check if slot is available
            var isAvailable = await IsSlotAvailableAsync(dto.DoctorId, dto.AppointmentDate, dto.StartTime);
            if (!isAvailable)
                throw new Exception("Time slot is not available");

            // Calculate end time (30 min default)
            var endTime = dto.StartTime.Add(TimeSpan.FromMinutes(30));

            var appointment = new Appointment
            {
                PatientId = patientId,
                DoctorId = dto.DoctorId,
                AppointmentDate = dto.AppointmentDate,
                StartTime = dto.StartTime,
                EndTime = endTime,
                Reason = dto.Reason,
                Status = "Scheduled",
                CreatedAt = DateTime.UtcNow
            };

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();

            return await MapToResponseDto(appointment);
        }

        public async Task<bool> CancelAppointmentAsync(int appointmentId, int userId, string role)
        {
            var appointment = await _context.Appointments.FindAsync(appointmentId);
            if (appointment == null)
                return false;

            // Check authorization
            if (role != "Admin" && appointment.PatientId != userId && appointment.DoctorId != userId)
                return false;

            appointment.Status = "Cancelled";
            await _context.SaveChangesAsync();

            _logger.LogInformation("Appointment {Id} cancelled by user {UserId}", appointmentId, userId);
            return true;
        }

        public async Task<AppointmentResponseDto?> GetAppointmentByIdAsync(int id)
        {
            var appointment = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .FirstOrDefaultAsync(a => a.Id == id);

            return appointment != null ? await MapToResponseDto(appointment) : null;
        }

        public async Task<IEnumerable<AppointmentResponseDto>> GetPatientAppointmentsAsync(int patientId)
        {
            var appointments = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Where(a => a.PatientId == patientId)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            var dtos = new List<AppointmentResponseDto>();
            foreach (var appointment in appointments)
            {
                dtos.Add(await MapToResponseDto(appointment));
            }
            return dtos;
        }

        public async Task<IEnumerable<AppointmentResponseDto>> GetDoctorAppointmentsAsync(int doctorId)
        {
            var appointments = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .Where(a => a.DoctorId == doctorId)
                .OrderBy(a => a.AppointmentDate)
                .ThenBy(a => a.StartTime)
                .ToListAsync();

            var dtos = new List<AppointmentResponseDto>();
            foreach (var appointment in appointments)
            {
                dtos.Add(await MapToResponseDto(appointment));
            }
            return dtos;
        }

        public async Task<IEnumerable<AppointmentResponseDto>> GetAllAppointmentsAsync()
        {
            var appointments = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .OrderByDescending(a => a.AppointmentDate)
                .ToListAsync();

            var dtos = new List<AppointmentResponseDto>();
            foreach (var appointment in appointments)
            {
                dtos.Add(await MapToResponseDto(appointment));
            }
            return dtos;
        }

        public async Task<bool> SetDoctorAvailabilityAsync(DoctorAvailabilityDto dto)
        {
            // Check if availability already exists for this day
            var existing = await _context.DoctorAvailabilities
                .FirstOrDefaultAsync(a => a.DoctorId == dto.DoctorId && a.DayOfWeek == dto.DayOfWeek);

            if (existing != null)
            {
                existing.StartTime = dto.StartTime;
                existing.EndTime = dto.EndTime;
                existing.SlotDurationMinutes = dto.SlotDurationMinutes;
                existing.IsActive = true;
            }
            else
            {
                var availability = new DoctorAvailability
                {
                    DoctorId = dto.DoctorId,
                    DayOfWeek = dto.DayOfWeek,
                    StartTime = dto.StartTime,
                    EndTime = dto.EndTime,
                    SlotDurationMinutes = dto.SlotDurationMinutes
                };
                _context.DoctorAvailabilities.Add(availability);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<DoctorAvailabilityDto>> GetDoctorAvailabilityAsync(int doctorId)
        {
            var availabilities = await _context.DoctorAvailabilities
                .Where(a => a.DoctorId == doctorId && a.IsActive)
                .ToListAsync();

            return availabilities.Select(a => new DoctorAvailabilityDto
            {
                DoctorId = a.DoctorId,
                DayOfWeek = a.DayOfWeek,
                StartTime = a.StartTime,
                EndTime = a.EndTime,
                SlotDurationMinutes = a.SlotDurationMinutes
            });
        }

        public async Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int doctorId, DateTime date)
        {
            var slots = new List<AvailableSlotDto>();

            // Get doctor's availability for this day of week
            var availability = await _context.DoctorAvailabilities
                .FirstOrDefaultAsync(a => a.DoctorId == doctorId && a.DayOfWeek == date.DayOfWeek && a.IsActive);

            if (availability == null)
                return slots;

            // Get existing appointments for this date
            var existingAppointments = await _context.Appointments
                .Where(a => a.DoctorId == doctorId && a.AppointmentDate.Date == date.Date && a.Status != "Cancelled")
                .ToListAsync();

            // Generate time slots
            var currentTime = availability.StartTime;
            while (currentTime < availability.EndTime)
            {
                var endSlot = currentTime.Add(TimeSpan.FromMinutes(availability.SlotDurationMinutes));
                var isBooked = existingAppointments.Any(a => a.StartTime == currentTime);

                slots.Add(new AvailableSlotDto
                {
                    Date = date,
                    StartTime = currentTime,
                    EndTime = endSlot,
                    IsAvailable = !isBooked
                });

                currentTime = endSlot;
            }

            return slots;
        }

        private async Task<bool> IsSlotAvailableAsync(int doctorId, DateTime date, TimeSpan startTime)
        {
            var slots = await GetAvailableSlotsAsync(doctorId, date);
            var slot = slots.FirstOrDefault(s => s.StartTime == startTime);
            return slot != null && slot.IsAvailable;
        }

        private async Task<AppointmentResponseDto> MapToResponseDto(Appointment appointment)
        {
            // Get patient name
            var patient = await _context.Users.FindAsync(appointment.PatientId);
            var doctor = await _context.Users.FindAsync(appointment.DoctorId);

            return new AppointmentResponseDto
            {
                Id = appointment.Id,
                PatientId = appointment.PatientId,
                PatientName = patient?.FullName ?? "Unknown",
                DoctorId = appointment.DoctorId,
                DoctorName = doctor?.FullName ?? "Unknown",
                AppointmentDate = appointment.AppointmentDate,
                StartTime = appointment.StartTime,
                EndTime = appointment.EndTime,
                Status = appointment.Status,
                Reason = appointment.Reason,
                Notes = appointment.Notes,
                CreatedAt = appointment.CreatedAt
            };
        }
        public async Task<IEnumerable<UserDto>> GetAllDoctorsAsync()
        {
            var doctors = await _context.Users
                .Where(u => u.Role == "Doctor" && u.IsActive)
                .Select(u => new UserDto
                {
                    Id = u.Id,
                    Email = u.Email,
                    FirstName = u.FirstName,
                    LastName = u.LastName,
                    Role = u.Role,
                    IsActive = u.IsActive
                })
                .ToListAsync();

            return doctors;
        }
    }
}