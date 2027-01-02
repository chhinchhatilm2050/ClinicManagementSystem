namespace ClinicManagementSystem.Models.ViewModels
{
    public class ReportViewModel
    {
        public string Period { get; set; } = "monthly";
        public int Year { get; set; }
        public int Month { get; set; }
        public DateTime RangeStartLocal { get; set; }
        public DateTime RangeEndLocal { get; set; }
        public string PeriodLabel { get; set; } = string.Empty;
        public string BreakdownTitle { get; set; } = string.Empty;
        public string BreakdownNote { get; set; } = string.Empty;
        public DateTime GeneratedAt { get; set; }
        public List<int> AvailableYears { get; set; } = new();

        public int TotalAppointments { get; set; }
        public int ScheduledAppointments { get; set; }
        public int CompletedAppointments { get; set; }
        public int CancelledAppointments { get; set; }

        public int TotalConsultations { get; set; }
        public int TotalPrescriptions { get; set; }
        public int TotalPrescribedQuantity { get; set; }

        public int TotalInvoices { get; set; }
        public int PaidInvoices { get; set; }
        public int UnpaidInvoices { get; set; }
        public int CancelledInvoices { get; set; }

        public decimal ConsultationFees { get; set; }
        public decimal MedicineRevenue { get; set; }
        public decimal Discounts { get; set; }
        public decimal NetRevenue { get; set; }
        public decimal CollectedRevenue { get; set; }
        public decimal OutstandingRevenue { get; set; }

        public int TotalMedicines { get; set; }
        public int LowStockMedicines { get; set; }

        public List<ReportBreakdownRowViewModel> BreakdownRows { get; set; } = new();
        public List<ReportPrescribedMedicineViewModel> PrescribedMedicines { get; set; } = new();
        public List<ReportLowStockMedicineViewModel> LowStockMedicineItems { get; set; } = new();
    }

    public class ReportBreakdownRowViewModel
    {
        public string Label { get; set; } = string.Empty;
        public string Sublabel { get; set; } = string.Empty;
        public int Appointments { get; set; }
        public int Consultations { get; set; }
        public int Invoices { get; set; }
        public decimal NetRevenue { get; set; }
    }

    public class ReportPrescribedMedicineViewModel
    {
        public string MedicineId { get; set; } = string.Empty;
        public string MedicineName { get; set; } = string.Empty;
        public int PrescriptionCount { get; set; }
        public int Quantity { get; set; }
        public decimal Subtotal { get; set; }
    }

    public class ReportLowStockMedicineViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int StockQuantity { get; set; }
        public int ReorderLevel { get; set; }
        public decimal UnitPrice { get; set; }
        public DateTime? ExpiryDate { get; set; }
    }
}
