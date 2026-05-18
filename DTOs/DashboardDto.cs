namespace HospitalAPI.DTOs
{
    public class DashboardStatsDto
    {
        // User Statistics
        public int TotalUsers { get; set; }
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int TotalAdmins { get; set; }
        public int ActiveUsers { get; set; }
        public int InactiveUsers { get; set; }

        // Appointment Statistics
        public int TotalAppointments { get; set; }
        public int ScheduledAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }
        public int TodayAppointments { get; set; }
        public int UpcomingAppointments { get; set; }

        // Financial Statistics
        public decimal TotalRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal WeeklyRevenue { get; set; }
        public decimal PendingPayments { get; set; }

        // Prescription Statistics
        public int TotalPrescriptions { get; set; }
        public int ActivePrescriptions { get; set; }

        // Recent Activity
        public List<RecentActivityDto> RecentActivities { get; set; } = new();
    }

    public class RecentActivityDto
    {
        public string ActivityType { get; set; } = string.Empty; // Appointment, Payment, Prescription
        public string Description { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public string? UserName { get; set; }
    }

    public class RevenueReportDto
    {
        public string Period { get; set; } = string.Empty;
        public decimal Amount { get; set; }
    }

    public class AppointmentReportDto
    {
        public string Period { get; set; } = string.Empty;
        public int Count { get; set; }
    }
}