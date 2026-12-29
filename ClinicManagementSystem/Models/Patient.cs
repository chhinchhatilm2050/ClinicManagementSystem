using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace ClinicManagementSystem.Models
{
    public class Patient
    {
        [BsonId]
        [BsonRepresentation(BsonType.ObjectId)]
        public string Id { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Gender { get; set; } = string.Empty;

        public int Age { get; set; }

        public string Phone { get; set; } = string.Empty;

        public string BloodType { get; set; } = "Unknown";

        public string Address { get; set; } = string.Empty;

        public List<string> Allergies { get; set; } = new();

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
