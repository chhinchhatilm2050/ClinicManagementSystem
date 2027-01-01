using ClinicManagementSystem.Models;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Doctor,Receptionist")]
    public class AppointmentController : Controller
    {
        private readonly MongoDbService _db;

        public AppointmentController(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<Appointment> Appointments => _db.GetCollection<Appointment>("appointments");
        private IMongoCollection<Patient> Patients => _db.GetCollection<Patient>("patients");
        private IMongoCollection<Doctor> Doctors => _db.GetCollection<Doctor>("doctors");
        private IMongoCollection<MedicalRecord> MedicalRecords => _db.GetCollection<MedicalRecord>("medical_records");

        public async Task<IActionResult> Index()
        {
            var appointments = await Appointments
                .Find(_ => true)
                .SortByDescending(a => a.AppointmentDate)
                .ToListAsync();

            var patients = await Patients
                .Find(_ => true)
                .ToListAsync();
            var doctors = await Doctors
                .Find(_ => true)
                .ToListAsync();

            var patientNames = patients.ToDictionary(p => p.Id, p => p.FullName);
            var doctorsById = doctors.ToDictionary(d => d.Id);

            var rows = appointments.Select(a =>
            {
                doctorsById.TryGetValue(a.DoctorId, out var doctor);
                return new AppointmentListItemViewModel
                {
                    Id = a.Id,
                    PatientName = patientNames.TryGetValue(a.PatientId, out var patientName) ? patientName : "Unknown patient",
                    DoctorName = doctor?.FullName ?? "Unknown doctor",
                    DoctorSpecialization = doctor?.Specialization ?? string.Empty,
                    AppointmentDate = a.AppointmentDate,
                    Reason = a.Reason,
                    Status = string.IsNullOrWhiteSpace(a.Status) ? "Scheduled" : a.Status
                };
            }).ToList();

            return View(rows);
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateSelectionsAsync();
            return View(new AppointmentViewModel { AppointmentDate = GetDefaultAppointmentTime() });
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(AppointmentViewModel model)
        {
            if (!ModelState.IsValid || !await ValidateReferencesAsync(model))
            {
                await PopulateSelectionsAsync();
                return View(model);
            }

            var appointmentDateUtc = ToUtc(model.AppointmentDate!.Value);
            if (await IsDoctorTimeSlotTakenAsync(model.DoctorId, appointmentDateUtc))
            {
                ModelState.AddModelError(nameof(model.AppointmentDate), "This doctor already has an appointment at the selected time. Please choose a different time.");
                await PopulateSelectionsAsync();
                return View(model);
            }

            var appointment = new Appointment
            {
                Id = ObjectId.GenerateNewId().ToString(),
                PatientId = model.PatientId,
                DoctorId = model.DoctorId,
                AppointmentDate = appointmentDateUtc,
                Reason = model.Reason.Trim(),
                Status = "Scheduled",
                CreatedAt = DateTime.UtcNow
            };

            await Appointments.InsertOneAsync(appointment);
            TempData["Success"] = "Appointment was scheduled successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var appointment = await FindAppointmentAsync(id);
            if (appointment == null)
            {
                TempData["Error"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateSelectionsAsync();
            var model = new AppointmentViewModel
            {
                Id = appointment.Id,
                PatientId = appointment.PatientId,
                DoctorId = appointment.DoctorId,
                AppointmentDate = appointment.AppointmentDate.ToLocalTime(),
                Reason = appointment.Reason
            };

            return View(model);
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, AppointmentViewModel model)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                TempData["Error"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid || !await ValidateReferencesAsync(model))
            {
                model.Id = id;
                await PopulateSelectionsAsync();
                return View(model);
            }

            var existing = await FindAppointmentAsync(id);
            if (existing == null)
            {
                TempData["Error"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            var appointmentDateUtc = ToUtc(model.AppointmentDate!.Value);
            if (await IsDoctorTimeSlotTakenAsync(model.DoctorId, appointmentDateUtc, existing.Id))
            {
                ModelState.AddModelError(nameof(model.AppointmentDate), "This doctor already has an appointment at the selected time. Please choose a different time.");
                model.Id = id;
                await PopulateSelectionsAsync();
                return View(model);
            }

            existing.PatientId = model.PatientId;
            existing.DoctorId = model.DoctorId;
            existing.AppointmentDate = appointmentDateUtc;
            existing.Reason = model.Reason.Trim();

            await Appointments.ReplaceOneAsync(a => a.Id == id, existing);
            TempData["Success"] = "Appointment was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var appointment = await FindAppointmentAsync(id);
            if (appointment == null)
            {
                TempData["Error"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            var hasMedicalRecord = await MedicalRecords
                .Find(r => r.AppointmentId == id)
                .AnyAsync();

            if (hasMedicalRecord)
            {
                TempData["Error"] = "Cannot delete this appointment because it has a linked medical record. Cancel the appointment instead.";
                return RedirectToAction(nameof(Index));
            }

            await Appointments.DeleteOneAsync(a => a.Id == id);
            TempData["Success"] = "Appointment was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateStatus(string id, string? status)
        {
            var appointment = await FindAppointmentAsync(id);
            if (appointment == null)
            {
                TempData["Error"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            var newStatus = NormalizeStatus(status);
            if (newStatus == null)
            {
                TempData["Error"] = "Invalid appointment status.";
                return RedirectToAction(nameof(Index));
            }

            if (string.Equals(appointment.Status, newStatus, StringComparison.OrdinalIgnoreCase))
            {
                return RedirectToAction(nameof(Index));
            }

            if (!string.Equals(newStatus, "Cancelled", StringComparison.Ordinal) &&
                await IsDoctorTimeSlotTakenAsync(appointment.DoctorId, appointment.AppointmentDate, appointment.Id))
            {
                TempData["Error"] = "Cannot update this appointment because the doctor already has another appointment at the same date and time.";
                return RedirectToAction(nameof(Index));
            }

            appointment.Status = newStatus;
            await Appointments.ReplaceOneAsync(a => a.Id == id, appointment);

            TempData["Success"] = $"Appointment status was updated to {newStatus}.";
            return RedirectToAction(nameof(Index));
        }

        private static string? NormalizeStatus(string? status)
        {
            var value = status?.Trim();
            return AppointmentViewModel.Statuses.FirstOrDefault(s =>
                string.Equals(s, value, StringComparison.OrdinalIgnoreCase));
        }

        private async Task<bool> ValidateReferencesAsync(AppointmentViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.PatientId) ||
                !ObjectId.TryParse(model.PatientId, out _) ||
                !await Patients.Find(p => p.Id == model.PatientId).AnyAsync())
            {
                ModelState.AddModelError(nameof(model.PatientId), "Selected patient was not found.");
            }

            if (string.IsNullOrWhiteSpace(model.DoctorId) ||
                !ObjectId.TryParse(model.DoctorId, out _) ||
                !await Doctors.Find(d => d.Id == model.DoctorId).AnyAsync())
            {
                ModelState.AddModelError(nameof(model.DoctorId), "Selected doctor was not found.");
            }

            return ModelState.IsValid;
        }

        private async Task PopulateSelectionsAsync()
        {
            var patients = await Patients
                .Find(_ => true)
                .SortBy(p => p.FullName)
                .ToListAsync();
            var doctors = await Doctors
                .Find(_ => true)
                .SortBy(d => d.FullName)
                .ToListAsync();

            var patientOptions = new List<SelectListItem>
            {
                new("Select patient", string.Empty)
            };
            patientOptions.AddRange(patients.Select(p => new SelectListItem(p.FullName, p.Id)));

            var doctorOptions = new List<SelectListItem>
            {
                new("Select doctor", string.Empty)
            };
            doctorOptions.AddRange(doctors.Select(d => new SelectListItem(
                d.IsAvailable
                    ? $"{d.FullName} — {d.Specialization}"
                    : $"{d.FullName} — {d.Specialization} (Unavailable)",
                d.Id)));

            ViewBag.Patients = patientOptions;
            ViewBag.Doctors = doctorOptions;
            ViewBag.PatientCount = patients.Count;
            ViewBag.DoctorCount = doctors.Count;
        }

        private async Task<bool> IsDoctorTimeSlotTakenAsync(string doctorId, DateTime appointmentDateUtc, string? excludeAppointmentId = null)
        {
            var filter = Builders<Appointment>.Filter.Eq(a => a.DoctorId, doctorId)
                & Builders<Appointment>.Filter.Eq(a => a.AppointmentDate, appointmentDateUtc)
                & Builders<Appointment>.Filter.Ne(a => a.Status, "Cancelled");

            if (!string.IsNullOrWhiteSpace(excludeAppointmentId))
            {
                filter &= Builders<Appointment>.Filter.Ne(a => a.Id, excludeAppointmentId);
            }

            return await Appointments.Find(filter).AnyAsync();
        }

        private async Task<Appointment?> FindAppointmentAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            return await Appointments.Find(a => a.Id == id).FirstOrDefaultAsync();
        }

        private static DateTime ToUtc(DateTime value)
        {
            return value.Kind switch
            {
                DateTimeKind.Utc => value,
                DateTimeKind.Local => value.ToUniversalTime(),
                _ => DateTime.SpecifyKind(value, DateTimeKind.Local).ToUniversalTime()
            };
        }

        private static DateTime GetDefaultAppointmentTime()
        {
            var now = DateTime.Now;
            return new DateTime(now.Year, now.Month, now.Day, now.Hour, 0, 0).AddHours(1);
        }
    }
}
