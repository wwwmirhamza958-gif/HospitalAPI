using System.ComponentModel.DataAnnotations;

namespace HospitalAPI.Models
{
    public class Invoice
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string InvoiceNumber { get; set; } = string.Empty;

        [Required]
        public int PatientId { get; set; }

        public int? AppointmentId { get; set; }

        [Required]
        [Range(0, 100000)]
        public decimal Amount { get; set; }

        [Range(0, 100000)]
        public decimal PaidAmount { get; set; } = 0;

        public decimal DueAmount => Amount - PaidAmount;

        public string Status { get; set; } = "Pending"; // Pending, Paid, PartiallyPaid

        public DateTime InvoiceDate { get; set; } = DateTime.UtcNow;
        public DateTime DueDate { get; set; }
        public DateTime? PaymentDate { get; set; }

        public string? Description { get; set; }

        // Stripe payment
        public string? StripePaymentIntentId { get; set; }

        public virtual User? Patient { get; set; }
    }
}