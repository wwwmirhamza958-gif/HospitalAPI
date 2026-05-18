using System.ComponentModel.DataAnnotations;

namespace HospitalAPI.DTOs
{
    public class CreatePrescriptionDto
    {
        [Required]
        public int PatientId { get; set; }

        public int? AppointmentId { get; set; }

        [Required]
        public string Diagnosis { get; set; } = string.Empty;

        public string? Symptoms { get; set; }
        public string? Notes { get; set; }

        public List<CreateMedicineDto> Medicines { get; set; } = new();
    }

    public class CreateMedicineDto
    {
        [Required]
        public string MedicineName { get; set; } = string.Empty;

        public string? Strength { get; set; }

        [Required]
        public string Dosage { get; set; } = string.Empty;

        [Required]
        public string Frequency { get; set; } = string.Empty;

        public string? Duration { get; set; }
        public string? Instructions { get; set; }
    }

    public class PrescriptionResponseDto
    {
        public int Id { get; set; }
        public string PrescriptionNumber { get; set; } = string.Empty;
        public int PatientId { get; set; }
        public string PatientName { get; set; } = string.Empty;
        public int DoctorId { get; set; }
        public string DoctorName { get; set; } = string.Empty;
        public int? AppointmentId { get; set; }
        public string Diagnosis { get; set; } = string.Empty;
        public string? Symptoms { get; set; }
        public string? Notes { get; set; }
        public DateTime PrescriptionDate { get; set; }
        public DateTime? ValidUntil { get; set; }
        public string Status { get; set; } = string.Empty;
        public List<MedicineResponseDto> Medicines { get; set; } = new();
    }

    public class MedicineResponseDto
    {
        public int Id { get; set; }
        public string MedicineName { get; set; } = string.Empty;
        public string? Strength { get; set; }
        public string Dosage { get; set; } = string.Empty;
        public string Frequency { get; set; } = string.Empty;
        public string? Duration { get; set; }
        public string? Instructions { get; set; }
    }
}