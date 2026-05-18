using HospitalAPI.DTOs;
using HospitalAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class PrescriptionsController : ControllerBase
    {
        private readonly IPrescriptionService _prescriptionService;

        public PrescriptionsController(IPrescriptionService prescriptionService)
        {
            _prescriptionService = prescriptionService;
        }

        [HttpPost]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> CreatePrescription([FromBody] CreatePrescriptionDto dto)
        {
            var doctorId = GetUserId();
            if (doctorId == null)
                return Unauthorized();

            try
            {
                var prescription = await _prescriptionService.CreatePrescriptionAsync(doctorId.Value, dto);
                return Ok(prescription);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("my-prescriptions")]
        public async Task<IActionResult> GetMyPrescriptions()
        {
            var userId = GetUserId();
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            if (userId == null)
                return Unauthorized();

            if (role == "Patient")
            {
                var prescriptions = await _prescriptionService.GetPatientPrescriptionsAsync(userId.Value);
                return Ok(prescriptions);
            }
            else if (role == "Doctor")
            {
                var prescriptions = await _prescriptionService.GetDoctorPrescriptionsAsync(userId.Value);
                return Ok(prescriptions);
            }
            else if (role == "Admin")
            {
                var prescriptions = await _prescriptionService.GetAllPrescriptionsAsync();
                return Ok(prescriptions);
            }

            return BadRequest("Invalid role");
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> GetPrescription(int id)
        {
            var userId = GetUserId();
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            var prescription = await _prescriptionService.GetPrescriptionByIdAsync(id);
            if (prescription == null)
                return NotFound();

            // Check access
            if (role != "Admin" && prescription.PatientId != userId && prescription.DoctorId != userId)
                return Forbid();

            return Ok(prescription);
        }

        [HttpPut("{id}/status")]
        [Authorize(Roles = "Doctor,Admin")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] string status)
        {
            var result = await _prescriptionService.UpdatePrescriptionStatusAsync(id, status);

            if (!result)
                return NotFound();

            return Ok(new { message = "Status updated successfully" });
        }

        [HttpGet("patients")]
        [Authorize(Roles = "Doctor")]
        public async Task<IActionResult> GetMyPatients()
        {
            var doctorId = GetUserId();
            if (doctorId == null)
                return Unauthorized();

            var patients = await _prescriptionService.GetPatientsForDoctorAsync(doctorId.Value);
            return Ok(patients);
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