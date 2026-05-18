using HospitalAPI.DTOs;

namespace HospitalAPI.Services
{
    public interface IPrescriptionService
    {
        Task<PrescriptionResponseDto> CreatePrescriptionAsync(int doctorId, CreatePrescriptionDto dto);
        Task<PrescriptionResponseDto?> GetPrescriptionByIdAsync(int id);
        Task<IEnumerable<PrescriptionResponseDto>> GetPatientPrescriptionsAsync(int patientId);
        Task<IEnumerable<PrescriptionResponseDto>> GetDoctorPrescriptionsAsync(int doctorId);
        Task<IEnumerable<PrescriptionResponseDto>> GetAllPrescriptionsAsync();
        Task<bool> UpdatePrescriptionStatusAsync(int id, string status);
        Task<IEnumerable<PatientDto>> GetPatientsForDoctorAsync(int doctorId);
    }

    public class PatientDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
    }
}