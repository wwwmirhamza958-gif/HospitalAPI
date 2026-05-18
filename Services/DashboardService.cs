using HospitalAPI.Data;
using HospitalAPI.DTOs;
using Microsoft.EntityFrameworkCore;

namespace HospitalAPI.Services
{
    public class DashboardService : IDashboardService
    {
        private readonly AppDbContext _context;
        private readonly ILogger<DashboardService> _logger;

        public DashboardService(AppDbContext context, ILogger<DashboardService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<DashboardStatsDto> GetDashboardStatsAsync()
        {
            var now = DateTime.UtcNow;
            var today = now.Date;
            var firstDayOfMonth = new DateTime(now.Year, now.Month, 1);
            var firstDayOfWeek = today.AddDays(-(int)today.DayOfWeek);

            // User Statistics
            var users = await _context.Users.ToListAsync();
            var patients = users.Where(u => u.Role == "Patient").ToList();
            var doctors = users.Where(u => u.Role == "Doctor").ToList();
            var admins = users.Where(u => u.Role == "Admin").ToList();

            // Appointment Statistics
            var appointments = await _context.Appointments.ToListAsync();
            var todayAppointments = appointments.Count(a => a.AppointmentDate.Date == today);
            var upcomingAppointments = appointments.Count(a => a.AppointmentDate.Date >= today && a.Status == "Scheduled");

            // Financial Statistics
            var invoices = await _context.Invoices.ToListAsync();
            var monthlyInvoices = invoices.Where(i => i.InvoiceDate >= firstDayOfMonth).ToList();
            var weeklyInvoices = invoices.Where(i => i.InvoiceDate >= firstDayOfWeek).ToList();

            // Prescription Statistics
            var prescriptions = await _context.Prescriptions.ToListAsync();

            // Recent Activities
            var recentActivities = await GetRecentActivitiesAsync();

            return new DashboardStatsDto
            {
                // User Stats
                TotalUsers = users.Count,
                TotalPatients = patients.Count,
                TotalDoctors = doctors.Count,
                TotalAdmins = admins.Count,
                ActiveUsers = users.Count(u => u.IsActive),
                InactiveUsers = users.Count(u => !u.IsActive),

                // Appointment Stats
                TotalAppointments = appointments.Count,
                ScheduledAppointments = appointments.Count(a => a.Status == "Scheduled"),
                CompletedAppointments = appointments.Count(a => a.Status == "Completed"),
                CancelledAppointments = appointments.Count(a => a.Status == "Cancelled"),
                TodayAppointments = todayAppointments,
                UpcomingAppointments = upcomingAppointments,

                // Financial Stats
                TotalRevenue = invoices.Sum(i => i.PaidAmount),
                MonthlyRevenue = monthlyInvoices.Sum(i => i.PaidAmount),
                WeeklyRevenue = weeklyInvoices.Sum(i => i.PaidAmount),
                PendingPayments = invoices.Where(i => i.Status != "Paid").Sum(i => i.Amount - i.PaidAmount),

                // Prescription Stats
                TotalPrescriptions = prescriptions.Count,
                ActivePrescriptions = prescriptions.Count(p => p.Status == "Active"),

                // Recent Activities
                RecentActivities = recentActivities
            };
        }

        public async Task<List<RevenueReportDto>> GetRevenueReportAsync(int months = 6)
        {
            var report = new List<RevenueReportDto>();
            var now = DateTime.UtcNow;

            for (int i = months - 1; i >= 0; i--)
            {
                var month = now.AddMonths(-i);
                var firstDay = new DateTime(month.Year, month.Month, 1);
                var lastDay = firstDay.AddMonths(1).AddDays(-1);

                var revenue = await _context.Invoices
                    .Where(i => i.PaymentDate.HasValue && i.PaymentDate.Value >= firstDay && i.PaymentDate.Value <= lastDay)
                    .SumAsync(i => i.PaidAmount);

                report.Add(new RevenueReportDto
                {
                    Period = month.ToString("MMM yyyy"),
                    Amount = revenue
                });
            }

            return report;
        }

        public async Task<List<AppointmentReportDto>> GetAppointmentReportAsync(int months = 6)
        {
            var report = new List<AppointmentReportDto>();
            var now = DateTime.UtcNow;

            for (int i = months - 1; i >= 0; i--)
            {
                var month = now.AddMonths(-i);
                var firstDay = new DateTime(month.Year, month.Month, 1);
                var lastDay = firstDay.AddMonths(1).AddDays(-1);

                var count = await _context.Appointments
                    .Where(a => a.AppointmentDate >= firstDay && a.AppointmentDate <= lastDay)
                    .CountAsync();

                report.Add(new AppointmentReportDto
                {
                    Period = month.ToString("MMM yyyy"),
                    Count = count
                });
            }

            return report;
        }

        public async Task<DashboardStatsDto> GetDoctorDashboardAsync(int doctorId)
        {
            var now = DateTime.UtcNow;
            var today = now.Date;

            var appointments = await _context.Appointments
                .Where(a => a.DoctorId == doctorId)
                .ToListAsync();

            var todayAppointments = appointments.Count(a => a.AppointmentDate.Date == today);
            var upcomingAppointments = appointments.Count(a => a.AppointmentDate.Date >= today && a.Status == "Scheduled");
            var completedAppointments = appointments.Count(a => a.Status == "Completed");

            return new DashboardStatsDto
            {
                TotalAppointments = appointments.Count,
                ScheduledAppointments = appointments.Count(a => a.Status == "Scheduled"),
                CompletedAppointments = completedAppointments,
                CancelledAppointments = appointments.Count(a => a.Status == "Cancelled"),
                TodayAppointments = todayAppointments,
                UpcomingAppointments = upcomingAppointments
            };
        }

        public async Task<DashboardStatsDto> GetPatientDashboardAsync(int patientId)
        {
            var invoices = await _context.Invoices
                .Where(i => i.PatientId == patientId)
                .ToListAsync();

            var appointments = await _context.Appointments
                .Where(a => a.PatientId == patientId)
                .ToListAsync();

            var prescriptions = await _context.Prescriptions
                .Where(p => p.PatientId == patientId)
                .ToListAsync();

            return new DashboardStatsDto
            {
                TotalAppointments = appointments.Count,
                UpcomingAppointments = appointments.Count(a => a.AppointmentDate >= DateTime.UtcNow && a.Status == "Scheduled"),
                CompletedAppointments = appointments.Count(a => a.Status == "Completed"),

                TotalRevenue = invoices.Sum(i => i.PaidAmount),
                PendingPayments = invoices.Where(i => i.Status != "Paid").Sum(i => i.Amount - i.PaidAmount),

                TotalPrescriptions = prescriptions.Count,
                ActivePrescriptions = prescriptions.Count(p => p.Status == "Active")
            };
        }

        private async Task<List<RecentActivityDto>> GetRecentActivitiesAsync()
        {
            var activities = new List<RecentActivityDto>();

            // Recent Appointments
            var recentAppointments = await _context.Appointments
                .Include(a => a.Patient)
                .Include(a => a.Doctor)
                .OrderByDescending(a => a.CreatedAt)
                .Take(5)
                .ToListAsync();

            foreach (var apt in recentAppointments)
            {
                activities.Add(new RecentActivityDto
                {
                    ActivityType = "Appointment",
                    Description = $"New appointment booked with Dr. {apt.Doctor?.FullName} for {apt.Patient?.FullName}",
                    Timestamp = apt.CreatedAt,
                    UserName = apt.Patient?.FullName
                });
            }

            // Recent Payments
            var recentInvoices = await _context.Invoices
                .Include(i => i.Patient)
                .Where(i => i.Status == "Paid")
                .OrderByDescending(i => i.PaymentDate)
                .Take(5)
                .ToListAsync();

            foreach (var inv in recentInvoices)
            {
                activities.Add(new RecentActivityDto
                {
                    ActivityType = "Payment",
                    Description = $"Payment of ${inv.Amount} received from {inv.Patient?.FullName}",
                    Timestamp = inv.PaymentDate ?? inv.InvoiceDate,
                    UserName = inv.Patient?.FullName
                });
            }

            // Recent Prescriptions
            var recentPrescriptions = await _context.Prescriptions
                .Include(p => p.Patient)
                .Include(p => p.Doctor)
                .OrderByDescending(p => p.PrescriptionDate)
                .Take(5)
                .ToListAsync();

            foreach (var rx in recentPrescriptions)
            {
                activities.Add(new RecentActivityDto
                {
                    ActivityType = "Prescription",
                    Description = $"Prescription issued to {rx.Patient?.FullName} by Dr. {rx.Doctor?.FullName}",
                    Timestamp = rx.PrescriptionDate,
                    UserName = rx.Doctor?.FullName
                });
            }

            return activities.OrderByDescending(a => a.Timestamp).Take(10).ToList();
        }
    }
}