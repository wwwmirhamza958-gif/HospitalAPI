using HospitalAPI.Data;
using HospitalAPI.DTOs;
using HospitalAPI.Models;
using Microsoft.EntityFrameworkCore;
using Stripe;

// ✅ Alias to avoid conflict
using InvoiceEntity = HospitalAPI.Models.Invoice;

namespace HospitalAPI.Services
{
    public class BillingService : IBillingService
    {
        private readonly AppDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly ILogger<BillingService> _logger;

        public BillingService(AppDbContext context, IConfiguration configuration, ILogger<BillingService> logger)
        {
            _context = context;
            _configuration = configuration;
            _logger = logger;

            StripeConfiguration.ApiKey = _configuration["Stripe:SecretKey"];
        }

        public async Task<InvoiceResponseDto> CreateInvoiceAsync(CreateInvoiceDto dto)
        {
            var patient = await _context.Users.FindAsync(dto.PatientId);
            if (patient == null)
                throw new Exception("Patient not found");

            var invoiceNumber = GenerateInvoiceNumber();

            // ✅ FIXED: use alias
            var invoice = new InvoiceEntity
            {
                InvoiceNumber = invoiceNumber,
                PatientId = dto.PatientId,
                AppointmentId = dto.AppointmentId,
                Amount = dto.Amount,
                PaidAmount = 0,
                Status = "Pending",
                InvoiceDate = DateTime.UtcNow,
                DueDate = DateTime.UtcNow.AddDays(30),
                Description = dto.Description ?? "Medical services"
            };

            _context.Invoices.Add(invoice);
            await _context.SaveChangesAsync();

            return await MapToResponseDto(invoice);
        }

        public async Task<InvoiceResponseDto?> GetInvoiceByIdAsync(int id)
        {
            var invoice = await _context.Invoices
                .Include(i => i.Patient)
                .FirstOrDefaultAsync(i => i.Id == id);

            return invoice != null ? await MapToResponseDto(invoice) : null;
        }

        public async Task<IEnumerable<InvoiceResponseDto>> GetPatientInvoicesAsync(int patientId)
        {
            var invoices = await _context.Invoices
                .Include(i => i.Patient)
                .Where(i => i.PatientId == patientId)
                .OrderByDescending(i => i.InvoiceDate)
                .ToListAsync();

            var dtos = new List<InvoiceResponseDto>();

            foreach (var invoice in invoices)
            {
                dtos.Add(await MapToResponseDto(invoice));
            }

            return dtos;
        }

        public async Task<IEnumerable<InvoiceResponseDto>> GetAllInvoicesAsync()
        {
            var invoices = await _context.Invoices
                .Include(i => i.Patient)
                .OrderByDescending(i => i.InvoiceDate)
                .ToListAsync();

            var dtos = new List<InvoiceResponseDto>();

            foreach (var invoice in invoices)
            {
                dtos.Add(await MapToResponseDto(invoice));
            }

            return dtos;
        }

        public async Task<PaymentSummaryDto> GetPaymentSummaryAsync(int patientId)
        {
            var invoices = await _context.Invoices
                .Where(i => i.PatientId == patientId)
                .ToListAsync();

            return new PaymentSummaryDto
            {
                TotalBilled = invoices.Sum(i => i.Amount),
                TotalPaid = invoices.Sum(i => i.PaidAmount),
                TotalDue = invoices.Sum(i => i.Amount - i.PaidAmount),
                TotalInvoices = invoices.Count,
                PaidInvoices = invoices.Count(i => i.Status == "Paid"),
                PendingInvoices = invoices.Count(i => i.Status == "Pending")
            };
        }

        public async Task<PaymentIntentResponse> CreateStripePaymentIntentAsync(int invoiceId)
        {
            try
            {
                var invoiceDto = await GetInvoiceByIdAsync(invoiceId);

                if (invoiceDto == null)
                    return new PaymentIntentResponse { Success = false, Message = "Invoice not found" };

                if (invoiceDto.DueAmount <= 0)
                    return new PaymentIntentResponse { Success = false, Message = "Invoice already paid" };

                var amountInCents = (long)(invoiceDto.DueAmount * 100);

                var options = new PaymentIntentCreateOptions
                {
                    Amount = amountInCents,
                    Currency = "usd",
                    PaymentMethodTypes = new List<string> { "card" },
                    Description = $"Hospital Bill - {invoiceDto.InvoiceNumber}",
                    Metadata = new Dictionary<string, string>
                    {
                        { "invoiceId", invoiceDto.Id.ToString() },
                        { "invoiceNumber", invoiceDto.InvoiceNumber },
                        { "patientId", invoiceDto.PatientId.ToString() }
                    }
                };

                var service = new PaymentIntentService();
                var paymentIntent = await service.CreateAsync(options);

                // Update DB invoice
                var dbInvoice = await _context.Invoices.FindAsync(invoiceId);
                if (dbInvoice != null)
                {
                    dbInvoice.StripePaymentIntentId = paymentIntent.Id;
                    await _context.SaveChangesAsync();
                }

                return new PaymentIntentResponse
                {
                    Success = true,
                    Message = "Payment intent created",
                    ClientSecret = paymentIntent.ClientSecret,
                    PaymentIntentId = paymentIntent.Id
                };
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Stripe error");
                return new PaymentIntentResponse
                {
                    Success = false,
                    Message = ex.Message
                };
            }
        }

        public async Task<bool> ConfirmStripePaymentAsync(string paymentIntentId)
        {
            try
            {
                var service = new PaymentIntentService();
                var paymentIntent = await service.GetAsync(paymentIntentId);

                if (paymentIntent.Status == "succeeded")
                {
                    var invoice = await _context.Invoices
                        .FirstOrDefaultAsync(i => i.StripePaymentIntentId == paymentIntentId);

                    if (invoice != null)
                    {
                        invoice.PaidAmount = invoice.Amount;
                        invoice.Status = "Paid";

                        await _context.SaveChangesAsync();

                        _logger.LogInformation("Payment confirmed for invoice {InvoiceNumber}", invoice.InvoiceNumber);

                        return true;
                    }
                }

                return false;
            }
            catch (StripeException ex)
            {
                _logger.LogError(ex, "Stripe confirm error");
                return false;
            }
        }

        private string GenerateInvoiceNumber()
        {
            return $"INV-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";
        }

        // ✅ FIXED: alias used here
        private async Task<InvoiceResponseDto> MapToResponseDto(InvoiceEntity invoice)
        {
            var patient = await _context.Users.FindAsync(invoice.PatientId);

            return new InvoiceResponseDto
            {
                Id = invoice.Id,
                InvoiceNumber = invoice.InvoiceNumber,
                PatientId = invoice.PatientId,
                PatientName = patient?.FullName ?? "Unknown",
                AppointmentId = invoice.AppointmentId,
                Amount = invoice.Amount,
                PaidAmount = invoice.PaidAmount,
                DueAmount = invoice.Amount - invoice.PaidAmount,
                Status = invoice.Status,
                InvoiceDate = invoice.InvoiceDate,
                DueDate = invoice.DueDate,
                Description = invoice.Description,
                StripePaymentIntentId = invoice.StripePaymentIntentId
            };
        }
    }
}