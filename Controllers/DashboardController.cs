using HospitalAPI.DTOs;
using HospitalAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class DashboardController : ControllerBase
    {
        private readonly IDashboardService _dashboardService;

        public DashboardController(IDashboardService dashboardService)
        {
            _dashboardService = dashboardService;
        }

        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAdminDashboard()
        {
            var stats = await _dashboardService.GetDashboardStatsAsync();
            return Ok(stats);
        }

        [HttpGet("doctor")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> GetDoctorDashboard()
        {
            var doctorId = GetUserId();
            if (doctorId == null)
                return Unauthorized();

            var stats = await _dashboardService.GetDoctorDashboardAsync(doctorId.Value);
            return Ok(stats);
        }

        [HttpGet("patient")]
        [Authorize(Roles = "Patient")]
        public async Task<IActionResult> GetPatientDashboard()
        {
            var patientId = GetUserId();
            if (patientId == null)
                return Unauthorized();

            var stats = await _dashboardService.GetPatientDashboardAsync(patientId.Value);
            return Ok(stats);
        }

        [HttpGet("revenue")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetRevenueReport([FromQuery] int months = 6)
        {
            var report = await _dashboardService.GetRevenueReportAsync(months);
            return Ok(report);
        }

        [HttpGet("appointments-report")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> GetAppointmentReport([FromQuery] int months = 6)
        {
            var report = await _dashboardService.GetAppointmentReportAsync(months);
            return Ok(report);
        }

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst("UserId") ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                return userId;
            return null;
        }
    }
}