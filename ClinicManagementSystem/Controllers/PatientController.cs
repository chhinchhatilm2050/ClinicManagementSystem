using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ClinicManagementSystem.Controllers
{
    [Authorize]
    public class PatientController : Controller
    {
        private readonly MongoDbService _db;

        public PatientController(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<Patient> Patients => _db.GetCollection<Patient>("patients");
        private IMongoCollection<Appointment> Appointments => _db.GetCollection<Appointment>("appointments");
        private IMongoCollection<MedicalRecord> MedicalRecords => _db.GetCollection<MedicalRecord>("medical_records");
        private IMongoCollection<Invoice> Invoices => _db.GetCollection<Invoice>("invoices");

        public async Task<IActionResult> Index(string? search)
        {
            var patients = await Patients
                .Find(_ => true)
                .SortBy(p => p.FullName)
                .ToListAsync();

            var term = search?.Trim();
            if (!string.IsNullOrWhiteSpace(term))
            {
                var digits = new string(term.Where(char.IsDigit).ToArray());
                patients = patients
                    .Where(p =>
                        p.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        p.Phone.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                        (digits.Length > 0 && new string(p.Phone.Where(char.IsDigit).ToArray()).Contains(digits)))
                    .ToList();
            }

            ViewData["Search"] = term;
            return View(patients);
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new PatientViewModel { BloodType = "Unknown" });
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(PatientViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var patient = new Patient
            {
                Id = ObjectId.GenerateNewId().ToString(),
                FullName = model.FullName.Trim(),
                Gender = model.Gender.Trim(),
                Age = model.Age,
                Phone = model.Phone.Trim(),
                BloodType = NormalizeBloodType(model.BloodType),
                Address = model.Address?.Trim() ?? string.Empty,
                Allergies = ParseAllergies(model.AllergiesText),
                CreatedAt = DateTime.UtcNow
            };

            await Patients.InsertOneAsync(patient);
            TempData["Success"] = $"Patient \"{patient.FullName}\" was added successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var patient = await FindPatientAsync(id);
            if (patient == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction(nameof(Index));
            }

            var model = new PatientViewModel
            {
                Id = patient.Id,
                FullName = patient.FullName,
                Gender = patient.Gender,
                Age = patient.Age,
                Phone = patient.Phone,
                BloodType = string.IsNullOrWhiteSpace(patient.BloodType) ? "Unknown" : patient.BloodType,
                Address = patient.Address,
                AllergiesText = string.Join(", ", patient.Allergies)
            };

            return View(model);
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, PatientViewModel model)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                model.Id = id;
                return View(model);
            }

            var existing = await Patients.Find(p => p.Id == id).FirstOrDefaultAsync();
            if (existing == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction(nameof(Index));
            }

            existing.FullName = model.FullName.Trim();
            existing.Gender = model.Gender.Trim();
            existing.Age = model.Age;
            existing.Phone = model.Phone.Trim();
            existing.BloodType = NormalizeBloodType(model.BloodType);
            existing.Address = model.Address?.Trim() ?? string.Empty;
            existing.Allergies = ParseAllergies(model.AllergiesText);

            await Patients.ReplaceOneAsync(p => p.Id == id, existing);
            TempData["Success"] = $"Patient \"{existing.FullName}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var patient = await FindPatientAsync(id);
            if (patient == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(patient);
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var patient = await FindPatientAsync(id);
            if (patient == null)
            {
                TempData["Error"] = "Patient not found.";
                return RedirectToAction(nameof(Index));
            }

            var patientId = patient.Id;
            var hasAppointments = await Appointments.Find(a => a.PatientId == patientId).AnyAsync();
            var hasMedicalRecords = await MedicalRecords.Find(r => r.PatientId == patientId).AnyAsync();
            var hasInvoices = await Invoices.Find(i => i.PatientId == patientId).AnyAsync();

            if (hasAppointments || hasMedicalRecords || hasInvoices)
            {
                TempData["Error"] = "Cannot delete this patient because they have linked appointments, medical records, or invoices.";
                return RedirectToAction(nameof(Index));
            }

            await Patients.DeleteOneAsync(p => p.Id == patientId);
            TempData["Success"] = $"Patient \"{patient.FullName}\" was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<Patient?> FindPatientAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            return await Patients.Find(p => p.Id == id).FirstOrDefaultAsync();
        }

        private static string NormalizeBloodType(string? bloodType)
        {
            var value = bloodType?.Trim();
            var match = PatientViewModel.BloodTypes.FirstOrDefault(b =>
                string.Equals(b, value, StringComparison.OrdinalIgnoreCase));
            return match ?? "Unknown";
        }

        private static List<string> ParseAllergies(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
            {
                return new List<string>();
            }

            return input
                .Split(new[] { ',', ';', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(a => !string.IsNullOrWhiteSpace(a))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }
    }
}
