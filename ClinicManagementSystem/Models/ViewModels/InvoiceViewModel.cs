using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.ViewModels
{
    public class InvoiceViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a patient.")]
        [Display(Name = "Patient")]
        public string PatientId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select an appointment.")]
        [Display(Name = "Appointment")]
        public string AppointmentId { get; set; } = string.Empty;

        [Display(Name = "Medical Record")]
        public string? MedicalRecordId { get; set; }

        [Range(0, 1000000, ErrorMessage = "Consultation fee must be between 0 and 1,000,000.")]
        [Display(Name = "Consultation Fee")]
        public decimal ConsultationFee { get; set; }

        [Range(0, 1000000, ErrorMessage = "Medicine total must be between 0 and 1,000,000.")]
        [Display(Name = "Medicine Total")]
        public decimal MedicineTotal { get; set; }

        [Range(0, 1000000, ErrorMessage = "Discount must be between 0 and 1,000,000.")]
        [Display(Name = "Discount")]
        public decimal Discount { get; set; }

        [Display(Name = "Grand Total")]
        public decimal GrandTotal { get; set; }

        public static readonly IReadOnlyList<string> Statuses = new[]
        {
            "Unpaid", "Paid", "Cancelled"
        };
    }

    public class AppointmentBillingOptionViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string PatientId { get; set; } = string.Empty;
        public string DoctorId { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public decimal ConsultationFee { get; set; }
    }

    public class MedicalRecordBillingOptionViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string PatientId { get; set; } = string.Empty;
        public string AppointmentId { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
        public decimal MedicineTotal { get; set; }
    }

    public class InvoiceListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string InvoiceNumber { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string AppointmentText { get; set; } = string.Empty;
        public decimal MedicineTotal { get; set; }
        public decimal GrandTotal { get; set; }
        public string Status { get; set; } = "Unpaid";
        public DateTime CreatedAt { get; set; }
    }

    public class InvoiceDetailsViewModel
    {
        public Invoice Invoice { get; set; } = new();
        public Patient? Patient { get; set; }
        public Appointment? Appointment { get; set; }
        public Doctor? Doctor { get; set; }
        public MedicalRecord? MedicalRecord { get; set; }
        public string InvoiceNumber { get; set; } = string.Empty;
        public List<PrescriptionItem> ItemizedPrescriptions { get; set; } = new();
    }
}
