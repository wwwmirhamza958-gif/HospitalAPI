using HospitalAPI.DTOs;

namespace HospitalAPI.Services
{
    public interface IDashboardService
    {
        Task<DashboardStatsDto> GetDashboardStatsAsync();
        Task<List<RevenueReportDto>> GetRevenueReportAsync(int months = 6);
        Task<List<AppointmentReportDto>> GetAppointmentReportAsync(int months = 6);
        Task<DashboardStatsDto> GetDoctorDashboardAsync(int doctorId);
        Task<DashboardStatsDto> GetPatientDashboardAsync(int patientId);
    }
}