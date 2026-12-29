using System.Security.Cryptography;
using ClinicManagementSystem.Models;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ClinicManagementSystem.Services
{
    public class DbSeeder
    {
        private readonly MongoDbService _db;
        private readonly ILogger<DbSeeder> _logger;

        public DbSeeder(MongoDbService db, ILogger<DbSeeder> logger)
        {
            _db = db;
            _logger = logger;
        }

        public async Task SeedAsync()
        {
            await SeedStaffAsync();
            await SeedCategoriesAsync();
            await SeedDoctorsAsync();
            await SeedPatientsAsync();
            await SeedMedicinesAsync();
            await SeedAppointmentsAsync();
            await SeedMedicalRecordsAsync();
            await SeedInvoicesAsync();
        }

        public static string HashPassword(string password)
        {
            var salt = RandomNumberGenerator.GetBytes(16);
            var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, 32);
            return $"{Convert.ToBase64String(salt)}.{Convert.ToBase64String(hash)}";
        }

        public static bool VerifyPassword(string password, string storedHash)
        {
            if (string.IsNullOrWhiteSpace(storedHash))
            {
                return false;
            }

            var parts = storedHash.Split('.');
            if (parts.Length != 2)
            {
                return false;
            }

            try
            {
                var salt = Convert.FromBase64String(parts[0]);
                var expected = Convert.FromBase64String(parts[1]);
                var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, 100_000, HashAlgorithmName.SHA256, expected.Length);
                return CryptographicOperations.FixedTimeEquals(actual, expected);
            }
            catch (FormatException)
            {
                return false;
            }
        }

        private static async Task<bool> IsEmptyAsync<T>(IMongoCollection<T> collection)
        {
            return await collection.CountDocumentsAsync(FilterDefinition<T>.Empty) == 0;
        }

        private async Task SeedStaffAsync()
        {
            var users = _db.GetCollection<User>("users");
            if (!await IsEmptyAsync(users))
            {
                return;
            }

            var staff = new List<User>
            {
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "System Administrator",
                    Username = "admin",
                    Email = "admin@clinic.local",
                    PasswordHash = HashPassword("Admin@123"),
                    Role = "Admin",
                    IsActive = true
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Dr. Omar Yousif",
                    Username = "doctor",
                    Email = "doctor@clinic.local",
                    PasswordHash = HashPassword("Doctor@123"),
                    Role = "Doctor",
                    IsActive = true
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Mariam Saleh",
                    Username = "reception",
                    Email = "reception@clinic.local",
                    PasswordHash = HashPassword("Reception@123"),
                    Role = "Receptionist",
                    IsActive = true
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Karim Nabil",
                    Username = "cashier",
                    Email = "cashier@clinic.local",
                    PasswordHash = HashPassword("Cashier@123"),
                    Role = "Cashier",
                    IsActive = true
                }
            };

            await users.InsertManyAsync(staff);
            _logger.LogInformation("Seeded {Count} staff users.", staff.Count);
        }

        private async Task SeedCategoriesAsync()
        {
            var categories = _db.GetCollection<MedicineCategory>("medicine_categories");
            if (!await IsEmptyAsync(categories))
            {
                return;
            }

            var items = new List<MedicineCategory>
            {
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    Name = "Antibiotics",
                    Description = "Medicines used to treat bacterial infections."
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    Name = "Analgesics",
                    Description = "Pain relief and fever-reducing medicines."
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    Name = "Cardiovascular",
                    Description = "Medicines for blood pressure and heart conditions."
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    Name = "Vitamins & Supplements",
                    Description = "Vitamins and nutritional supplements."
                }
            };

            await categories.InsertManyAsync(items);
            _logger.LogInformation("Seeded {Count} medicine categories.", items.Count);
        }

        private async Task SeedDoctorsAsync()
        {
            var doctors = _db.GetCollection<Doctor>("doctors");
            if (!await IsEmptyAsync(doctors))
            {
                return;
            }

            var items = new List<Doctor>
            {
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Dr. Omar Yousif",
                    Specialization = "General Medicine",
                    Phone = "0771000001",
                    ConsultationFee = 25m,
                    IsAvailable = true
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Dr. Huda Salim",
                    Specialization = "Pediatrics",
                    Phone = "0771000002",
                    ConsultationFee = 30m,
                    IsAvailable = true
                }
            };

            await doctors.InsertManyAsync(items);
            _logger.LogInformation("Seeded {Count} doctors.", items.Count);
        }

        private async Task SeedPatientsAsync()
        {
            var patients = _db.GetCollection<Patient>("patients");
            if (!await IsEmptyAsync(patients))
            {
                return;
            }

            var items = new List<Patient>
            {
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Aisha Khan",
                    Gender = "Female",
                    Age = 29,
                    Phone = "0771234567",
                    BloodType = "O+",
                    Address = "12 Main Street",
                    Allergies = new List<string> { "Penicillin" }
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Sara Ali",
                    Gender = "Female",
                    Age = 34,
                    Phone = "0772345678",
                    BloodType = "B+",
                    Address = "45 Garden Avenue",
                    Allergies = new List<string>()
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Mohammed Hassan",
                    Gender = "Male",
                    Age = 52,
                    Phone = "0773456789",
                    BloodType = "Unknown",
                    Address = "8 River Road",
                    Allergies = new List<string> { "Aspirin" }
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    FullName = "Lina Farah",
                    Gender = "Female",
                    Age = 41,
                    Phone = "0774567890",
                    BloodType = "A-",
                    Address = "22 Hill Street",
                    Allergies = new List<string>()
                }
            };

            await patients.InsertManyAsync(items);
            _logger.LogInformation("Seeded {Count} patients.", items.Count);
        }

        private async Task SeedMedicinesAsync()
        {
            var medicines = _db.GetCollection<Medicine>("medicines");
            if (!await IsEmptyAsync(medicines))
            {
                return;
            }

            var categories = await _db.GetCollection<MedicineCategory>("medicine_categories")
                .Find(FilterDefinition<MedicineCategory>.Empty)
                .ToListAsync();

            if (categories.Count == 0)
            {
                _logger.LogWarning("Skipping medicine seed because no medicine categories exist.");
                return;
            }

            var categoryIds = categories
                .GroupBy(c => c.Name)
                .ToDictionary(g => g.Key, g => g.First().Id, StringComparer.OrdinalIgnoreCase);

            string? GetCategoryId(string name)
            {
                return categoryIds.TryGetValue(name, out var id) ? id : null;
            }

            var items = new List<Medicine>();
            void AddMedicine(string categoryName, string name, decimal price, int stock, int reorderLevel, DateTime? expiryDate)
            {
                var categoryId = GetCategoryId(categoryName);
                if (categoryId == null)
                {
                    return;
                }

                items.Add(new Medicine
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    CategoryId = categoryId,
                    Name = name,
                    UnitPrice = price,
                    StockQuantity = stock,
                    ReorderLevel = reorderLevel,
                    ExpiryDate = expiryDate
                });
            }

            AddMedicine("Antibiotics", "Amoxicillin 500mg", 8.50m, 40, 10, DateTime.UtcNow.Date.AddMonths(18));
            AddMedicine("Antibiotics", "Azithromycin 250mg", 12.75m, 6, 10, DateTime.UtcNow.Date.AddMonths(12));
            AddMedicine("Analgesics", "Paracetamol 500mg", 2.50m, 120, 20, DateTime.UtcNow.Date.AddMonths(24));
            AddMedicine("Analgesics", "Ibuprofen 400mg", 4.00m, 8, 10, DateTime.UtcNow.Date.AddMonths(15));
            AddMedicine("Cardiovascular", "Amlodipine 5mg", 6.20m, 35, 10, DateTime.UtcNow.Date.AddMonths(20));
            AddMedicine("Vitamins & Supplements", "Vitamin C 1000mg", 5.10m, 50, 15, DateTime.UtcNow.Date.AddMonths(18));

            if (items.Count == 0)
            {
                _logger.LogWarning("Skipping medicine seed because none of the expected categories were found.");
                return;
            }

            await medicines.InsertManyAsync(items);
            _logger.LogInformation("Seeded {Count} medicines.", items.Count);
        }

        private async Task SeedAppointmentsAsync()
        {
            var appointments = _db.GetCollection<Appointment>("appointments");
            if (!await IsEmptyAsync(appointments))
            {
                return;
            }

            var patients = await _db.GetCollection<Patient>("patients")
                .Find(FilterDefinition<Patient>.Empty)
                .Limit(3)
                .ToListAsync();
            var doctors = await _db.GetCollection<Doctor>("doctors")
                .Find(FilterDefinition<Doctor>.Empty)
                .Limit(2)
                .ToListAsync();

            if (patients.Count == 0 || doctors.Count == 0)
            {
                _logger.LogWarning("Skipping appointment seed because patients or doctors are missing.");
                return;
            }

            var today = DateTime.UtcNow.Date;
            var doctorA = doctors[0];
            var doctorB = doctors.Count > 1 ? doctors[1] : doctors[0];
            var patientB = patients.Count > 1 ? patients[1] : patients[0];
            var patientC = patients.Count > 2 ? patients[2] : patients[0];

            var items = new List<Appointment>
            {
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    PatientId = patients[0].Id,
                    DoctorId = doctorA.Id,
                    AppointmentDate = today.AddHours(9).AddMinutes(30),
                    Reason = "Fever and sore throat",
                    Status = "Scheduled",
                    CreatedAt = DateTime.UtcNow
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    PatientId = patientB.Id,
                    DoctorId = doctorA.Id,
                    AppointmentDate = today.AddDays(-1).AddHours(10),
                    Reason = "Follow-up checkup",
                    Status = "Completed",
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    PatientId = patientC.Id,
                    DoctorId = doctorB.Id,
                    AppointmentDate = today.AddDays(-2).AddHours(11),
                    Reason = "Persistent dry cough",
                    Status = "Completed",
                    CreatedAt = DateTime.UtcNow.AddDays(-3)
                },
                new()
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    PatientId = patients[0].Id,
                    DoctorId = doctorA.Id,
                    AppointmentDate = today.AddDays(1).AddHours(14),
                    Reason = "Blood pressure review",
                    Status = "Scheduled",
                    CreatedAt = DateTime.UtcNow
                }
            };

            await appointments.InsertManyAsync(items);
            _logger.LogInformation("Seeded {Count} appointments.", items.Count);
        }

        private async Task SeedMedicalRecordsAsync()
        {
            var records = _db.GetCollection<MedicalRecord>("medical_records");
            if (!await IsEmptyAsync(records))
            {
                return;
            }

            var completedAppointments = await _db.GetCollection<Appointment>("appointments")
                .Find(Builders<Appointment>.Filter.Eq(a => a.Status, "Completed"))
                .SortBy(a => a.AppointmentDate)
                .ToListAsync();

            if (completedAppointments.Count == 0)
            {
                _logger.LogWarning("Skipping medical record seed because there are no completed appointments.");
                return;
            }

            var medicines = await _db.GetCollection<Medicine>("medicines")
                .Find(FilterDefinition<Medicine>.Empty)
                .ToListAsync();

            Medicine? FindMedicine(string nameFragment)
            {
                return medicines.FirstOrDefault(m => m.Name.Contains(nameFragment, StringComparison.OrdinalIgnoreCase));
            }

            PrescriptionItem? BuildItem(Medicine? medicine, string dosage, int quantity)
            {
                if (medicine == null)
                {
                    return null;
                }

                return new PrescriptionItem
                {
                    MedicineId = medicine.Id,
                    MedicineName = medicine.Name,
                    Dosage = dosage,
                    Quantity = quantity,
                    UnitPrice = medicine.UnitPrice,
                    Subtotal = medicine.UnitPrice * quantity
                };
            }

            var amoxicillin = FindMedicine("Amoxicillin");
            var paracetamol = FindMedicine("Paracetamol");
            var azithromycin = FindMedicine("Azithromycin");
            var vitaminC = FindMedicine("Vitamin C");

            var items = new List<MedicalRecord>();
            var firstAppointment = completedAppointments[0];
            var firstPrescriptions = new List<PrescriptionItem>();
            var amoxItem = BuildItem(amoxicillin, "1 capsule three times daily for 7 days", 21);
            var paraItem = BuildItem(paracetamol, "1 tablet every 6 hours as needed", 10);
            if (amoxItem != null) firstPrescriptions.Add(amoxItem);
            if (paraItem != null) firstPrescriptions.Add(paraItem);

            items.Add(new MedicalRecord
            {
                Id = ObjectId.GenerateNewId().ToString(),
                PatientId = firstAppointment.PatientId,
                DoctorId = firstAppointment.DoctorId,
                AppointmentId = firstAppointment.Id,
                Symptoms = "Fever, sore throat, and mild headache for three days.",
                Diagnosis = "Acute tonsillitis",
                Notes = "Rest, increase fluid intake, and return if fever persists beyond 48 hours.",
                Prescriptions = firstPrescriptions,
                CreatedAt = DateTime.UtcNow.AddDays(-1)
            });

            if (completedAppointments.Count > 1)
            {
                var secondAppointment = completedAppointments[1];
                var secondPrescriptions = new List<PrescriptionItem>();
                var azithroItem = BuildItem(azithromycin, "1 tablet daily for 3 days", 6);
                var vitCItem = BuildItem(vitaminC, "1 tablet daily after meals", 20);
                if (azithroItem != null) secondPrescriptions.Add(azithroItem);
                if (vitCItem != null) secondPrescriptions.Add(vitCItem);

                items.Add(new MedicalRecord
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    PatientId = secondAppointment.PatientId,
                    DoctorId = secondAppointment.DoctorId,
                    AppointmentId = secondAppointment.Id,
                    Symptoms = "Persistent dry cough and chest tightness.",
                    Diagnosis = "Upper respiratory tract infection",
                    Notes = "Avoid cold drinks and complete the prescribed antibiotic course.",
                    Prescriptions = secondPrescriptions,
                    CreatedAt = DateTime.UtcNow.AddDays(-2)
                });
            }

            await records.InsertManyAsync(items);
            _logger.LogInformation("Seeded {Count} medical records.", items.Count);
        }

        private async Task SeedInvoicesAsync()
        {
            var invoices = _db.GetCollection<Invoice>("invoices");
            if (!await IsEmptyAsync(invoices))
            {
                return;
            }

            var records = await _db.GetCollection<MedicalRecord>("medical_records")
                .Find(FilterDefinition<MedicalRecord>.Empty)
                .ToListAsync();

            if (records.Count == 0)
            {
                _logger.LogWarning("Skipping invoice seed because there are no medical records.");
                return;
            }

            var appointments = await _db.GetCollection<Appointment>("appointments")
                .Find(FilterDefinition<Appointment>.Empty)
                .ToListAsync();
            var doctors = await _db.GetCollection<Doctor>("doctors")
                .Find(FilterDefinition<Doctor>.Empty)
                .ToListAsync();

            var appointmentsById = appointments.GroupBy(a => a.Id).ToDictionary(g => g.Key, g => g.First());
            var doctorsById = doctors.GroupBy(d => d.Id).ToDictionary(g => g.Key, g => g.First());

            var items = new List<Invoice>();
            var index = 0;

            foreach (var record in records)
            {
                if (!appointmentsById.TryGetValue(record.AppointmentId, out var appointment))
                {
                    continue;
                }

                if (!doctorsById.TryGetValue(record.DoctorId, out var doctor))
                {
                    continue;
                }

                var medicineTotal = record.Prescriptions.Sum(p => p.Subtotal);
                var discount = index == 0 ? 5m : 0m;
                if (discount > doctor.ConsultationFee + medicineTotal)
                {
                    discount = 0m;
                }

                var isPaid = index == 0;
                items.Add(new Invoice
                {
                    Id = ObjectId.GenerateNewId().ToString(),
                    PatientId = record.PatientId,
                    AppointmentId = record.AppointmentId,
                    MedicalRecordId = record.Id,
                    ConsultationFee = doctor.ConsultationFee,
                    MedicineTotal = medicineTotal,
                    Discount = discount,
                    GrandTotal = doctor.ConsultationFee + medicineTotal - discount,
                    Status = isPaid ? "Paid" : "Unpaid",
                    PaidAt = isPaid ? DateTime.UtcNow.AddDays(-1) : null,
                    CreatedAt = DateTime.UtcNow.AddDays(index == 0 ? -1 : 0)
                });

                index++;
            }

            if (items.Count == 0)
            {
                _logger.LogWarning("Skipping invoice seed because no matching appointments or doctors were found.");
                return;
            }

            await invoices.InsertManyAsync(items);
            _logger.LogInformation("Seeded {Count} invoices.", items.Count);
        }
    }
}
