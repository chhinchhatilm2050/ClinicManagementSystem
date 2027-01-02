using System.ComponentModel.DataAnnotations;

namespace ClinicManagementSystem.Models.ViewModels
{
    public class MedicineViewModel
    {
        public string Id { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please select a category.")]
        [Display(Name = "Category")]
        public string CategoryId { get; set; } = string.Empty;

        [Required(ErrorMessage = "Medicine name is required.")]
        [StringLength(150, ErrorMessage = "Medicine name cannot exceed 150 characters.")]
        [Display(Name = "Medicine Name")]
        public string Name { get; set; } = string.Empty;

        [Range(typeof(decimal), "0", "1000000", ErrorMessage = "Unit price must be between 0 and 1,000,000.")]
        [Display(Name = "Unit Price")]
        public decimal UnitPrice { get; set; }

        [Range(0, 1000000, ErrorMessage = "Stock quantity must be between 0 and 1,000,000.")]
        [Display(Name = "Stock Quantity")]
        public int StockQuantity { get; set; }

        [Range(0, 1000000, ErrorMessage = "Reorder level must be between 0 and 1,000,000.")]
        [Display(Name = "Reorder Level")]
        public int ReorderLevel { get; set; } = 10;

        [Display(Name = "Expiry Date")]
        public DateTime? ExpiryDate { get; set; }
    }

    public class MedicineListItemViewModel
    {
        public string Id { get; set; } = string.Empty;
        public string CategoryId { get; set; } = string.Empty;
        public string CategoryName { get; set; } = "Uncategorized";
        public bool CategoryIsActive { get; set; } = true;
        public string Name { get; set; } = string.Empty;
        public decimal UnitPrice { get; set; }
        public int StockQuantity { get; set; }
        public int ReorderLevel { get; set; }
        public DateTime? ExpiryDate { get; set; }

        public bool IsLowStock => StockQuantity <= ReorderLevel;
    }
}
