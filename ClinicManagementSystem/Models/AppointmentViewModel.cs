using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models
{
    public class AppointmentViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a patient.")]
        [Display(Name = "Patient")]
        public string PatientId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a doctor.")]
        [Display(Name = "Doctor")]
        public string DoctorId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Appointment date and time is required.")]
        [Display(Name = "Appointment Date")]
        public DateTime? AppointmentDate { get; set; }

        [Required(ErrorMessage = "Reason for visit is required.")]
        [StringLength(500, ErrorMessage = "Reason cannot exceed 500 characters.")]
        [Display(Name = "Reason for Visit")]
        public string Reason { get; set; } = string.Empty;

        public static readonly IReadOnlyList<string> Statuses = new[]
        {
            "Scheduled", "Completed", "Cancelled"
        };
    }

    public class AppointmentListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string PatientName { get; set; } = string.Empty;
        public string DoctorName { get; set; } = string.Empty;
        public string DoctorSpecialization { get; set; } = string.Empty;
        public DateTime AppointmentDate { get; set; }
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Scheduled";
    }
}
