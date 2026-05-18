using HospitalAPI.DTOs;
using HospitalAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HospitalAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class AppointmentsController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;
        private readonly ILogger<AppointmentsController> _logger;

        public AppointmentsController(IAppointmentService appointmentService, ILogger<AppointmentsController> logger)
        {
            _appointmentService = appointmentService;
            _logger = logger;
        }

        [HttpPost]
        public async Task<IActionResult> CreateAppointment([FromBody] CreateAppointmentDto dto)
        {
            var userId = GetUserId();
            if (userId == null)
                return Unauthorized();

            try
            {
                var appointment = await _appointmentService.CreateAppointmentAsync(userId.Value, dto);
                return Ok(appointment);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> CancelAppointment(int id, [FromBody] CancelAppointmentDto? dto)
        {
            var userId = GetUserId();
            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "";

            if (userId == null)
                return Unauthorized();

            var result = await _appointmentService.CancelAppointmentAsync(id, userId.Value, role);
            if (!result)
                return NotFound();

            return Ok(new { message = "Appointment cancelled successfully" });
        }

        [HttpGet("my-appointments")]
        public async Task<IActionResult> GetMyAppointments()
        {
            var userId = GetUserId();
            var role = User.FindFirst(ClaimTypes.Role)?.Value ?? "";

            if (userId == null)
                return Unauthorized();

            if (role == "Patient")
            {
                var appointments = await _appointmentService.GetPatientAppointmentsAsync(userId.Value);
                return Ok(appointments);
            }
            else if (role == "Doctor")
            {
                var appointments = await _appointmentService.GetDoctorAppointmentsAsync(userId.Value);
                return Ok(appointments);
            }
            else if (role == "Admin")
            {
                var appointments = await _appointmentService.GetAllAppointmentsAsync();
                return Ok(appointments);
            }

            return BadRequest("Invalid role");
        }

        [HttpGet("doctor/{doctorId}/available-slots")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAvailableSlots(int doctorId, DateTime date)
        {
            var slots = await _appointmentService.GetAvailableSlotsAsync(doctorId, date);
            return Ok(slots);
        }

        [HttpGet("doctors")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAllDoctors()
        {
            var doctors = await _appointmentService.GetAllDoctorsAsync();
            return Ok(doctors);
        }

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst("UserId") ?? User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                return userId;
            return null;
        }
    }
}