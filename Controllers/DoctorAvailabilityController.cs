using HospitalAPI.DTOs;
using HospitalAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace HospitalAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Doctor,Admin")]
    public class DoctorAvailabilityController : ControllerBase
    {
        private readonly IAppointmentService _appointmentService;

        public DoctorAvailabilityController(IAppointmentService appointmentService)
        {
            _appointmentService = appointmentService;
        }

        [HttpPost]
        public async Task<IActionResult> SetAvailability([FromBody] DoctorAvailabilityDto dto)
        {
            var userId = GetUserId();
            if (userId == null)
                return Unauthorized();

            // If user is Doctor, use their ID, if Admin, use provided ID
            var doctorId = User.IsInRole("Admin") ? dto.DoctorId : userId.Value;
            dto.DoctorId = doctorId;

            var result = await _appointmentService.SetDoctorAvailabilityAsync(dto);
            return Ok(new { message = "Availability set successfully" });
        }

        [HttpGet("doctor/{doctorId}")]
        public async Task<IActionResult> GetAvailability(int doctorId)
        {
            var availabilities = await _appointmentService.GetDoctorAvailabilityAsync(doctorId);
            return Ok(availabilities);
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