namespace ClinicManagementSystem.Models
{
    public class PrescriptionItem
    {
        public string MedicineId { get; set; } = string.Empty;

        public string MedicineName { get; set; } = string.Empty;

        public string Dosage { get; set; } = string.Empty;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public decimal Subtotal { get; set; }
    }
}
