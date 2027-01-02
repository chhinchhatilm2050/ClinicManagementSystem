using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.ViewModels
{
    public class MedicalRecordViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a patient.")]
        [Display(Name = "Patient")]
        public string PatientId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a doctor.")]
        [Display(Name = "Doctor")]
        public string DoctorId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select an appointment.")]
        [Display(Name = "Appointment")]
        public string AppointmentId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Symptoms are required.")]
        [StringLength(1000, ErrorMessage = "Symptoms cannot exceed 1,000 characters.")]
        public string Symptoms { get; set; } = string.Empty;

        [Required(ErrorMessage = "Diagnosis is required.")]
        [StringLength(1000, ErrorMessage = "Diagnosis cannot exceed 1,000 characters.")]
        public string Diagnosis { get; set; } = string.Empty;

        [StringLength(2000, ErrorMessage = "Notes cannot exceed 2,000 characters.")]
        public string? Notes { get; set; }

        public List<PrescriptionRowViewModel> Prescriptions { get; set; } = new();
    }

    public class PrescriptionRowViewModel
    {
        public string RowKey { get; set; } = "0";

        public string MedicineId { get; set; } = string.Empty;

        public string Dosage { get; set; } = string.Empty;

        public int Quantity { get; set; } = 1;

        public string MedicineName { get; set; } = string.Empty;

        public decimal UnitPrice { get; set; }

        public decimal Subtotal { get; set; }
    }

    public class AppointmentOptionViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string PatientId { get; set; } = string.Empty;
        public string DoctorId { get; set; } = string.Empty;
        public string Label { get; set; } = string.Empty;
    }

    public class MedicalRecordListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string Diagnosis { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int PrescriptionCount { get; set; }
    }

    public class MedicalRecordDetailsViewModel
    {
        public MedicalRecord Record { get; set; } = new();
        public Patient? Patient { get; set; }
        public Doctor? Doctor { get; set; }
        public Appointment? Appointment { get; set; }

        public decimal MedicineTotal => Record.Prescriptions?.Sum(p => p.Subtotal) ?? 0m;
    }
}
