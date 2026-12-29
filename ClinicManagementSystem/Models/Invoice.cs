using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ClinicManagementSystem.Models
{
    public class Invoice
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        public string PatientId { get; set; } = string.Empty;

        public string AppointmentId { get; set; } = string.Empty;

        public string? MedicalRecordId { get; set; }

        public decimal ConsultationFee { get; set; }

        public decimal MedicineTotal { get; set; }

        public decimal Discount { get; set; }

        public decimal GrandTotal { get; set; }

        public string Status { get; set; } = "Unpaid";

        public DateTime? PaidAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
