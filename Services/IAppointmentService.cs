using HospitalAPI.DTOs;

namespace HospitalAPI.Services
{
    public interface IAppointmentService
    {
        Task<AppointmentResponseDto?> CreateAppointmentAsync(int patientId, CreateAppointmentDto dto);
        Task<bool> CancelAppointmentAsync(int appointmentId, int userId, string role);
        Task<AppointmentResponseDto?> GetAppointmentByIdAsync(int id);
        Task<IEnumerable<AppointmentResponseDto>> GetPatientAppointmentsAsync(int patientId);
        Task<IEnumerable<AppointmentResponseDto>> GetDoctorAppointmentsAsync(int doctorId);
        Task<IEnumerable<AppointmentResponseDto>> GetAllAppointmentsAsync();
        Task<bool> SetDoctorAvailabilityAsync(DoctorAvailabilityDto dto);
        Task<IEnumerable<DoctorAvailabilityDto>> GetDoctorAvailabilityAsync(int doctorId);
        Task<List<AvailableSlotDto>> GetAvailableSlotsAsync(int doctorId, DateTime date);
        Task<IEnumerable<UserDto>> GetAllDoctorsAsync();
    }
}