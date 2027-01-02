using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.ViewModels
{
    public class PatientViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Full name is required.")]
        [StringLength(120, ErrorMessage = "Full name cannot exceed 120 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a gender.")]
        public string Gender { get; set; } = string.Empty;

        [Range(0, 120, ErrorMessage = "Age must be between 0 and 120.")]
        public int Age { get; set; }

        [Required(ErrorMessage = "Phone number is required.")]
        [StringLength(30, ErrorMessage = "Phone number cannot exceed 30 characters.")]
        [RegularExpression(@"^[0-9+\-\s()]{6,30}$", ErrorMessage = "Enter a valid phone number.")]
        public string Phone { get; set; } = string.Empty;

        [Display(Name = "Blood Type")]
        public string BloodType { get; set; } = "Unknown";

        [StringLength(250, ErrorMessage = "Address cannot exceed 250 characters.")]
        public string Address { get; set; } = string.Empty;

        [Display(Name = "Allergies")]
        public string? AllergiesText { get; set; }

        public static readonly IReadOnlyList<string> Genders = new[]
        {
            "Male", "Female", "Other"
        };

        public static readonly IReadOnlyList<string> BloodTypes = new[]
        {
            "Unknown", "A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"
        };
    }
}
