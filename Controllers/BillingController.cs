using HospitalAPI.Data;
using HospitalAPI.DTOs;
using HospitalAPI.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HospitalAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class BillingController : ControllerBase
    {
        private readonly IBillingService _billingService;
        private readonly AppDbContext _context;  // Add this line


        public BillingController(IBillingService billingService, AppDbContext context)
        {
            _billingService = billingService;
            _context = context;  // Add this line

        }

        [HttpPost("invoices")]
        [Authorize(Roles = "Admin,BillingStaff")]
        public async Task<IActionResult> CreateInvoice([FromBody] CreateInvoiceDto dto)
        {
            try
            {
                var invoice = await _billingService.CreateInvoiceAsync(dto);
                return Ok(invoice);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("my-invoices")]
        public async Task<IActionResult> GetMyInvoices()
        {
            var userId = GetUserId();
            if (userId == null)
                return Unauthorized();

            var invoices = await _billingService.GetPatientInvoicesAsync(userId.Value);
            return Ok(invoices);
        }

        [HttpGet("summary")]
        public async Task<IActionResult> GetMySummary()
        {
            var userId = GetUserId();
            if (userId == null)
                return Unauthorized();

            var summary = await _billingService.GetPaymentSummaryAsync(userId.Value);
            return Ok(summary);
        }

        [HttpGet("invoices/{id}")]
        public async Task<IActionResult> GetInvoice(int id)
        {
            var userId = GetUserId();
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            var invoice = await _billingService.GetInvoiceByIdAsync(id);
            if (invoice == null)
                return NotFound();

            // Check access
            if (role != "Admin" && invoice.PatientId != userId)
                return Forbid();

            return Ok(invoice);
        }

        [HttpPost("create-payment-intent")]
        public async Task<IActionResult> CreatePaymentIntent([FromBody] PaymentIntentRequest request)
        {
            var userId = GetUserId();
            var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

            var invoice = await _billingService.GetInvoiceByIdAsync(request.InvoiceId);
            if (invoice == null)
                return NotFound();

            if (role != "Admin" && invoice.PatientId != userId)
                return Forbid();

            var result = await _billingService.CreateStripePaymentIntentAsync(request.InvoiceId);

            if (result.Success)
                return Ok(new { clientSecret = result.ClientSecret });

            return BadRequest(new { error = result.Message });
        }

        [HttpPost("confirm-payment/{paymentIntentId}")]
        public async Task<IActionResult> ConfirmPayment(string paymentIntentId)
        {
            var result = await _billingService.ConfirmStripePaymentAsync(paymentIntentId);

            if (result)
                return Ok(new { success = true, message = "Payment confirmed" });

            return BadRequest(new { success = false, message = "Payment confirmation failed" });
        }

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst("UserId") ?? User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier);
            if (userIdClaim != null && int.TryParse(userIdClaim.Value, out int userId))
                return userId;
            return null;
        }
        [HttpPost("mark-paid/{id}")]
        [Authorize(Roles = "Admin,BillingStaff")]
        public async Task<IActionResult> MarkInvoiceAsPaid(int id)
        {
            var invoice = await _context.Invoices.FindAsync(id);
            if (invoice == null)
                return NotFound();

            invoice.PaidAmount = invoice.Amount;
            invoice.Status = "Paid";
            invoice.PaymentDate = DateTime.UtcNow;
            await _context.SaveChangesAsync();

            return Ok(new { message = "Invoice marked as paid" });
        }
    }
}