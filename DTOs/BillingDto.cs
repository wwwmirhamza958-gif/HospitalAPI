using System.ComponentModel.DataAnnotations;

namespace HospitalAPI.DTOs
{
    public class CreateInvoiceDto
    {
        [Required]
        public int PatientId { get; set; }

        public int? AppointmentId { get; set; }

        [Required]
        [Range(1, 10000)]
        public decimal Amount { get; set; }

        public string? Description { get; set; }
    }

    public class InvoiceResponseDto
    {
        public int Id { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int? AppointmentId { get; set; }
        public decimal Amount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal DueAmount { get; set; }
        public string Status { get; set; } = string.Empty;
        public DateTime InvoiceDate { get; set; }
        public DateTime DueDate { get; set; }
        public string? Description { get; set; }
        public string? StripePaymentIntentId { get; set; }
    }

    public class PaymentIntentRequest
    {
        [Required]
        public int InvoiceId { get; set; }
    }

    public class PaymentIntentResponse
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? ClientSecret { get; set; }
        public string? PaymentIntentId { get; set; }
    }

    public class PaymentSummaryDto
    {
        public decimal TotalBilled { get; set; }
        public decimal TotalPaid { get; set; }
        public decimal TotalDue { get; set; }
        public int TotalInvoices { get; set; }
        public int PaidInvoices { get; set; }
        public int PendingInvoices { get; set; }
    }
}