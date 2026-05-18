using System.ComponentModel.DataAnnotations;

namespace HospitalAPI.Models
{
    public class Prescription
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PatientId { get; set; }

        [Required]
        public int DoctorId { get; set; }

        public int? AppointmentId { get; set; }

        [Required]
        public string Diagnosis { get; set; } = string.Empty;

        public string? Symptoms { get; set; }
        public string? Notes { get; set; }

        public DateTime PrescriptionDate { get; set; } = DateTime.UtcNow;
        public string PrescriptionNumber { get; set; }
        public DateTime? ValidUntil { get; set; }

        public string Status { get; set; } = "Active";

        public virtual User? Patient { get; set; }
        public virtual User? Doctor { get; set; }
        public virtual ICollection<PrescriptionMedicine> Medicines { get; set; } = new List<PrescriptionMedicine>();
    }

    public class PrescriptionMedicine
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int PrescriptionId { get; set; }

        [Required]
        public string MedicineName { get; set; } = string.Empty;

        public string? Strength { get; set; }

        [Required]
        public string Dosage { get; set; } = string.Empty;

        [Required]
        public string Frequency { get; set; } = string.Empty;

        public string? Duration { get; set; }
        public string? Instructions { get; set; }

        public virtual Prescription? Prescription { get; set; }
    }
}