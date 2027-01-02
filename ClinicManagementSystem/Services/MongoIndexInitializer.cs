using ClinicManagementSystem.Models;
using MongoDB.Driver;

namespace ClinicManagementSystem.Services
{
    public class MongoIndexInitializer
    {
        private readonly MongoDbService _db;
        private readonly ILogger<MongoIndexInitializer> _logger;

        public MongoIndexInitializer(MongoDbService db, ILogger<MongoIndexInitializer> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task EnsureIndexesAsync()
        {
            var patients = _db.GetCollection<Patient>("patients");
            await patients.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<Patient>(
                    Builders<Patient>.IndexKeys
                        .Ascending(p => p.FullName)
                        .Ascending(p => p.Id),
                    new CreateIndexOptions { Name = "ix_patients_fullName_id" }),
                new CreateIndexModel<Patient>(
                    Builders<Patient>.IndexKeys.Ascending(p => p.Phone),
                    new CreateIndexOptions { Name = "ix_patients_phone" })
            });

            var appointments = _db.GetCollection<Appointment>("appointments");
            await appointments.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<Appointment>(
                    Builders<Appointment>.IndexKeys
                        .Descending(a => a.AppointmentDate)
                        .Ascending(a => a.Id),
                    new CreateIndexOptions { Name = "ix_appointments_appointmentDate_id" }),
                new CreateIndexModel<Appointment>(
                    Builders<Appointment>.IndexKeys
                        .Ascending(a => a.Status)
                        .Descending(a => a.AppointmentDate)
                        .Ascending(a => a.Id),
                    new CreateIndexOptions { Name = "ix_appointments_status_appointmentDate_id" }),
                new CreateIndexModel<Appointment>(
                    Builders<Appointment>.IndexKeys
                        .Ascending(a => a.DoctorId)
                        .Ascending(a => a.AppointmentDate)
                        .Ascending(a => a.Id),
                    new CreateIndexOptions { Name = "ix_appointments_doctorId_appointmentDate_id" })
            });

            var medicalRecords = _db.GetCollection<MedicalRecord>("medical_records");
            await medicalRecords.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<MedicalRecord>(
                    Builders<MedicalRecord>.IndexKeys
                        .Descending(r => r.CreatedAt)
                        .Ascending(r => r.Id),
                    new CreateIndexOptions { Name = "ix_medical_records_createdAt_id" })
            });

            var invoices = _db.GetCollection<Invoice>("invoices");
            await invoices.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<Invoice>(
                    Builders<Invoice>.IndexKeys
                        .Descending(i => i.CreatedAt)
                        .Ascending(i => i.Id),
                    new CreateIndexOptions { Name = "ix_invoices_createdAt_id" }),
                new CreateIndexModel<Invoice>(
                    Builders<Invoice>.IndexKeys
                        .Ascending(i => i.Status)
                        .Descending(i => i.CreatedAt)
                        .Ascending(i => i.Id),
                    new CreateIndexOptions { Name = "ix_invoices_status_createdAt_id" })
            });

            var medicines = _db.GetCollection<Medicine>("medicines");
            await medicines.Indexes.CreateManyAsync(new[]
            {
                new CreateIndexModel<Medicine>(
                    Builders<Medicine>.IndexKeys
                        .Ascending(m => m.Name)
                        .Ascending(m => m.Id),
                    new CreateIndexOptions { Name = "ix_medicines_name_id" }),
                new CreateIndexModel<Medicine>(
                    Builders<Medicine>.IndexKeys
                        .Ascending(m => m.CategoryId)
                        .Ascending(m => m.Name)
                        .Ascending(m => m.Id),
                    new CreateIndexOptions { Name = "ix_medicines_categoryId_name_id" })
            });

            _logger.LogInformation("Ensured MongoDB indexes for patients, appointments, medical_records, invoices, and medicines.");
        }
    }
}
