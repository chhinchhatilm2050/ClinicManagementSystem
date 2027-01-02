using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.ViewModels
{
    public class MedicineCategoryViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(80, ErrorMessage = "Category name cannot exceed 80 characters.")]
        [Display(Name = "Category Name")]
        public string Name { get; set; } = string.Empty;

        [StringLength(300, ErrorMessage = "Description cannot exceed 300 characters.")]
        public string Description { get; set; } = string.Empty;

        [Display(Name = "Active")]
        public bool IsActive { get; set; } = true;
    }
}
