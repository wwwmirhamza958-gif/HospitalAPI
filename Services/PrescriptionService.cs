using HospitalAPI.Data;
using HospitalAPI.DTOs;
using HospitalAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace HospitalAPI.Services
{
    public class PrescriptionService : IPrescriptionService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<PrescriptionService> _logger;

        public PrescriptionService(AppDbContext context, ILogger<PrescriptionService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<PrescriptionResponseDto> CreatePrescriptionAsync(int doctorId, CreatePrescriptionDto dto)
        {
            var doctor = await _context.Users.FindAsync(doctorId);
            if (doctor == null || doctor.Role != "Doctor")
                throw new Exception("Invalid doctor");

            var patient = await _context.Users.FindAsync(dto.PatientId);
            if (patient == null || patient.Role != "Patient")
                throw new Exception("Invalid patient");

            var prescriptionNumber = GeneratePrescriptionNumber();

            var prescription = new Prescription
            {
                PrescriptionNumber = prescriptionNumber,
                PatientId = dto.PatientId,
                DoctorId = doctorId,
                AppointmentId = dto.AppointmentId,
                Diagnosis = dto.Diagnosis,
                Symptoms = dto.Symptoms,
                Notes = dto.Notes,
                PrescriptionDate = DateTime.UtcNow,
                ValidUntil = DateTime.UtcNow.AddMonths(6),
                Status = "Active"
            };

            _context.Prescriptions.Add(prescription);
            await _context.SaveChangesAsync();

            // Add medicines
            foreach (var medicineDto in dto.Medicines)
            {
                var medicine = new PrescriptionMedicine
                {
                    PrescriptionId = prescription.Id,
                    MedicineName = medicineDto.MedicineName,
                    Strength = medicineDto.Strength,
                    Dosage = medicineDto.Dosage,
                    Frequency = medicineDto.Frequency,
                    Duration = medicineDto.Duration,
                    Instructions = medicineDto.Instructions
                };
                _context.PrescriptionMedicines.Add(medicine);
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Prescription {Number} created for patient {PatientName}",
                prescriptionNumber, patient.FullName);

            return await MapToResponseDto(prescription);
        }

        public async Task<PrescriptionResponseDto?> GetPrescriptionByIdAsync(int id)
        {
            var prescription = await _context.Prescriptions
                .Include(p => p.Patient)
                .Include(p => p.Doctor)
                .Include(p => p.Medicines)
                .FirstOrDefaultAsync(p => p.Id == id);

            return prescription != null ? await MapToResponseDto(prescription) : null;
        }

        public async Task<IEnumerable<PrescriptionResponseDto>> GetPatientPrescriptionsAsync(int patientId)
        {
            var prescriptions = await _context.Prescriptions
                .Include(p => p.Patient)
                .Include(p => p.Doctor)
                .Include(p => p.Medicines)
                .Where(p => p.PatientId == patientId)
                .OrderByDescending(p => p.PrescriptionDate)
                .ToListAsync();

            var dtos = new List<PrescriptionResponseDto>();
            foreach (var prescription in prescriptions)
            {
                dtos.Add(await MapToResponseDto(prescription));
            }
            return dtos;
        }

        public async Task<IEnumerable<PrescriptionResponseDto>> GetDoctorPrescriptionsAsync(int doctorId)
        {
            var prescriptions = await _context.Prescriptions
                .Include(p => p.Patient)
                .Include(p => p.Doctor)
                .Include(p => p.Medicines)
                .Where(p => p.DoctorId == doctorId)
                .OrderByDescending(p => p.PrescriptionDate)
                .ToListAsync();

            var dtos = new List<PrescriptionResponseDto>();
            foreach (var prescription in prescriptions)
            {
                dtos.Add(await MapToResponseDto(prescription));
            }
            return dtos;
        }

        public async Task<IEnumerable<PrescriptionResponseDto>> GetAllPrescriptionsAsync()
        {
            var prescriptions = await _context.Prescriptions
                .Include(p => p.Patient)
                .Include(p => p.Doctor)
                .Include(p => p.Medicines)
                .OrderByDescending(p => p.PrescriptionDate)
                .ToListAsync();

            var dtos = new List<PrescriptionResponseDto>();
            foreach (var prescription in prescriptions)
            {
                dtos.Add(await MapToResponseDto(prescription));
            }
            return dtos;
        }

        public async Task<bool> UpdatePrescriptionStatusAsync(int id, string status)
        {
            var prescription = await _context.Prescriptions.FindAsync(id);
            if (prescription == null)
                return false;

            prescription.Status = status;
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<PatientDto>> GetPatientsForDoctorAsync(int doctorId)
        {
            // Get patients who have had appointments with this doctor
            var patients = await _context.Appointments
                .Where(a => a.DoctorId == doctorId && a.Status == "Scheduled")
                .Select(a => a.Patient)
                .Distinct()
                .Select(p => new PatientDto
                {
                    Id = p.Id,
                    Name = p.FullName,
                    Email = p.Email
                })
                .ToListAsync();

            return patients;
        }

        private string GeneratePrescriptionNumber()
        {
            return $"RX-{DateTime.Now:yyyyMMdd}-{Guid.NewGuid().ToString()[..6].ToUpper()}";
        }

        private async Task<PrescriptionResponseDto> MapToResponseDto(Prescription prescription)
        {
            var patient = await _context.Users.FindAsync(prescription.PatientId);
            var doctor = await _context.Users.FindAsync(prescription.DoctorId);

            return new PrescriptionResponseDto
            {
                Id = prescription.Id,
                PrescriptionNumber = prescription.PrescriptionNumber,
                PatientId = prescription.PatientId,
                PatientName = patient?.FullName ?? "Unknown",
                DoctorId = prescription.DoctorId,
                DoctorName = doctor?.FullName ?? "Unknown",
                AppointmentId = prescription.AppointmentId,
                Diagnosis = prescription.Diagnosis,
                Symptoms = prescription.Symptoms,
                Notes = prescription.Notes,
                PrescriptionDate = prescription.PrescriptionDate,
                ValidUntil = prescription.ValidUntil,
                Status = prescription.Status,
                Medicines = prescription.Medicines.Select(m => new MedicineResponseDto
                {
                    Id = m.Id,
                    MedicineName = m.MedicineName,
                    Strength = m.Strength,
                    Dosage = m.Dosage,
                    Frequency = m.Frequency,
                    Duration = m.Duration,
                    Instructions = m.Instructions
                }).ToList()
            };
        }
    }
}