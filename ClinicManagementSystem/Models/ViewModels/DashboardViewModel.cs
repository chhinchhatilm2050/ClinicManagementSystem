namespace ClinicManagementSystem.Models.ViewModels
{
    public class DashboardViewModel
    {
        public string Role { get; set; } = "Staff";
        public string StaffName { get; set; } = "there";
        public int TotalPatients { get; set; }
        public int TotalDoctors { get; set; }
        public int TodayAppointments { get; set; }
        public int TodayScheduledAppointments { get; set; }
        public int TodayCompletedAppointments { get; set; }
        public int UpcomingAppointments { get; set; }
        public int TotalMedicalRecords { get; set; }
        public int TodayConsultations { get; set; }
        public int LowStockMedicines { get; set; }
        public int TotalInvoices { get; set; }
        public decimal TotalInvoicesAmount { get; set; }
        public int UnpaidInvoices { get; set; }
        public decimal UnpaidInvoicesTotal { get; set; }
        public int PaidInvoices { get; set; }
        public decimal PaidInvoicesTotal { get; set; }
        public decimal ConsultationRevenue { get; set; }
        public decimal MedicineRevenue { get; set; }
        public decimal DiscountsTotal { get; set; }
        public decimal NetRevenue { get; set; }
        public int TotalStaff { get; set; }
        public int ActiveStaff { get; set; }
        public int AdminStaffCount { get; set; }
        public int DoctorStaffCount { get; set; }
        public int ReceptionistStaffCount { get; set; }
        public int CashierStaffCount { get; set; }
        public DateTime Today { get; set; }
        public List<DashboardActivityViewModel> RecentActivity { get; set; } = new();
        public List<DashboardAppointmentViewModel> TodayAppointmentItems { get; set; } = new();
        public List<DashboardAppointmentViewModel> UpcomingAppointmentItems { get; set; } = new();
        public List<DashboardAppointmentViewModel> ConsultationQueueItems { get; set; } = new();
        public List<DashboardLowStockMedicineViewModel> LowStockMedicineItems { get; set; } = new();
        public List<DashboardMedicalRecordViewModel> RecentRecordItems { get; set; } = new();
        public List<DashboardInvoiceViewModel> RecentInvoiceItems { get; set; } = new();
        public List<DashboardInvoiceViewModel> PendingInvoiceItems { get; set; } = new();
        public List<DashboardPatientViewModel> RecentPatientItems { get; set; } = new();
        public List<DashboardStaffViewModel> StaffMembers { get; set; } = new();
    }

    public class DashboardAppointmentViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string PatientId { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Scheduled";
        public string BadgeClass { get; set; } = "badge-scheduled";
    }

    public class DashboardLowStockMedicineViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public int ReorderLevel { get; set; }
    }

    public class DashboardMedicalRecordViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string PatientId { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string Diagnosis { get; set; } = string.Empty;
        public int PrescriptionCount { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class DashboardInvoiceViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public string PatientId { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public decimal GrandTotal { get; set; }
        public string Status { get; set; } = "Unpaid";
        public string BadgeClass { get; set; } = "badge-unpaid";
        public DateTime CreatedAt { get; set; }
    }

    public class DashboardPatientViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Phone { get; set; } = string.Empty;
        public string BloodType { get; set; } = "Unknown";
        public DateTime CreatedAt { get; set; }
    }

    public class DashboardStaffViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public bool IsActive { get; set; }
        public string RoleBadgeClass { get; set; } = "dashboard-role-badge";
    }

    public class DashboardActivityViewModel
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string IconClass { get; set; } = "bi bi-activity";
        public string ToneClass { get; set; } = "tone-blue";
        public string? BadgeText { get; set; }
        public string BadgeClass { get; set; } = "badge-neutral";
        public DateTime Timestamp { get; set; }
        public string Url { get; set; } = "#";
    }
}
