using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.ViewModels
{
    public class DoctorViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(120, ErrorMessage = "Full name cannot exceed 120 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Specialization is required.")]
        [StringLength(100, ErrorMessage = "Specialization cannot exceed 100 characters.")]
        public string Specialization { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [StringLength(30, ErrorMessage = "Phone number cannot exceed 30 characters.")]
        [RegularExpression(@"^[0-9+\-\s()]{6,30}$", ErrorMessage = "Enter a valid phone number.")]
        public string Phone { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Consultation fee must be between 0 and 1,000,000.")]
        [Display(Name = "Consultation Fee")]
        public decimal ConsultationFee { get; set; }

        [Display(Name = "Available for appointments")]
        public bool IsAvailable { get; set; } = true;
    }
}
