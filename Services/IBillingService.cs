using HospitalAPI.DTOs;

namespace HospitalAPI.Services
{
    public interface IBillingService
    {
        Task<InvoiceResponseDto> CreateInvoiceAsync(CreateInvoiceDto dto);
        Task<InvoiceResponseDto?> GetInvoiceByIdAsync(int id);
        Task<IEnumerable<InvoiceResponseDto>> GetPatientInvoicesAsync(int patientId);
        Task<IEnumerable<InvoiceResponseDto>> GetAllInvoicesAsync();
        Task<PaymentSummaryDto> GetPaymentSummaryAsync(int patientId);
        Task<PaymentIntentResponse> CreateStripePaymentIntentAsync(int invoiceId);
        Task<bool> ConfirmStripePaymentAsync(string paymentIntentId);
    }
}