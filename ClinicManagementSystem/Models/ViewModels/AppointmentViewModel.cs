using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.ViewModels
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

        [Range(15, 60, ErrorMessage = "Duration must be between 15 and 60 minutes.")]
        [Display(Name = "Duration")]
        public int DurationMinutes { get; set; } = DefaultDurationMinutes;

        public const int DefaultDurationMinutes = 30;
        public const int MaxDurationMinutes = 60;

        public static readonly IReadOnlyList<int> DurationOptions = new[] { 15, 30, 45, 60 };

        public static int NormalizeDuration(int? durationMinutes)
        {
            return durationMinutes is >= 15 and <= MaxDurationMinutes
                ? durationMinutes.Value
                : DefaultDurationMinutes;
        }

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
        public int DurationMinutes { get; set; } = AppointmentViewModel.DefaultDurationMinutes;
        public string Reason { get; set; } = string.Empty;
        public string Status { get; set; } = "Scheduled";
    }
}
