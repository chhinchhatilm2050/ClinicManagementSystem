using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ClinicManagementSystem.Models
{
    public class Appointment
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        public string PatientId { get; set; } = string.Empty;

        public string DoctorId { get; set; } = string.Empty;

        public DateTime AppointmentDate { get; set; }

        public int DurationMinutes { get; set; } = 30;

        public string Reason { get; set; } = string.Empty;

        public string Status { get; set; } = "Scheduled";

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
