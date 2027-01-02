using ClinicManagementSystem.Models;
using ClinicManagementSystem.Models.ViewModels;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Doctor,Receptionist")]
    public class DoctorController : Controller
    {
        private readonly MongoDbService _db;

        public DoctorController(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<Doctor> Doctors => _db.GetCollection<Doctor>("doctors");
        private IMongoCollection<Appointment> Appointments => _db.GetCollection<Appointment>("appointments");
        private IMongoCollection<MedicalRecord> MedicalRecords => _db.GetCollection<MedicalRecord>("medical_records");

        public async Task<IActionResult> Index()
        {
            var doctors = await Doctors
                .Find(_ => true)
                .SortBy(d => d.FullName)
                .ToListAsync();

            return View(doctors);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new DoctorViewModel { IsAvailable = true });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DoctorViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var doctor = new Doctor
            {
                Id = ObjectId.GenerateNewId().ToString(),
                FullName = model.FullName.Trim(),
                Specialization = model.Specialization.Trim(),
                Phone = model.Phone.Trim(),
                ConsultationFee = decimal.Round(model.ConsultationFee, 2, MidpointRounding.AwayFromZero),
                IsAvailable = model.IsAvailable
            };

            await Doctors.InsertOneAsync(doctor);
            TempData["Success"] = $"Doctor \"{doctor.FullName}\" was added successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var doctor = await FindDoctorAsync(id);
            if (doctor == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction(nameof(Index));
            }

            var model = new DoctorViewModel
            {
                Id = doctor.Id,
                FullName = doctor.FullName,
                Specialization = doctor.Specialization,
                Phone = doctor.Phone,
                ConsultationFee = doctor.ConsultationFee,
                IsAvailable = doctor.IsAvailable
            };

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, DoctorViewModel model)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid)
            {
                model.Id = id;
                return View(model);
            }

            var existing = await Doctors.Find(d => d.Id == id).FirstOrDefaultAsync();
            if (existing == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction(nameof(Index));
            }

            existing.FullName = model.FullName.Trim();
            existing.Specialization = model.Specialization.Trim();
            existing.Phone = model.Phone.Trim();
            existing.ConsultationFee = decimal.Round(model.ConsultationFee, 2, MidpointRounding.AwayFromZero);
            existing.IsAvailable = model.IsAvailable;

            await Doctors.ReplaceOneAsync(d => d.Id == id, existing);
            TempData["Success"] = $"Doctor \"{existing.FullName}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var doctor = await FindDoctorAsync(id);
            if (doctor == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(doctor);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var doctor = await FindDoctorAsync(id);
            if (doctor == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction(nameof(Index));
            }

            var hasAppointments = await Appointments
                .Find(a => a.DoctorId == id)
                .AnyAsync();
            var hasMedicalRecords = await MedicalRecords
                .Find(r => r.DoctorId == id)
                .AnyAsync();

            if (hasAppointments || hasMedicalRecords)
            {
                TempData["Error"] = $"Cannot delete doctor \"{doctor.FullName}\" because they have linked appointments or medical records. Mark the doctor as unavailable instead.";
                return RedirectToAction(nameof(Index));
            }

            await Doctors.DeleteOneAsync(d => d.Id == id);
            TempData["Success"] = $"Doctor \"{doctor.FullName}\" was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAvailability(string id)
        {
            var doctor = await FindDoctorAsync(id);
            if (doctor == null)
            {
                TempData["Error"] = "Doctor not found.";
                return RedirectToAction(nameof(Index));
            }

            doctor.IsAvailable = !doctor.IsAvailable;
            await Doctors.ReplaceOneAsync(d => d.Id == id, doctor);

            TempData["Success"] = doctor.IsAvailable
                ? $"Doctor \"{doctor.FullName}\" is now available."
                : $"Doctor \"{doctor.FullName}\" is now unavailable.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<Doctor?> FindDoctorAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            return await Doctors.Find(d => d.Id == id).FirstOrDefaultAsync();
        }
    }
}
