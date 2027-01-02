using System.Globalization;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Models.ViewModels;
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

        public async Task<IActionResult> Index(string? status, int? page, int? pageSize)
        {
            var normalizedStatus = NormalizeStatus(status);
            var filter = normalizedStatus == null
                ? FilterDefinition<Appointment>.Empty
                : Builders<Appointment>.Filter.Eq(a => a.Status, normalizedStatus);
            var sort = Builders<Appointment>.Sort
                .Descending(a => a.AppointmentDate)
                .Ascending(a => a.Id);
            var pagedAppointments = await PaginationService.GetPagedAsync(Appointments, filter, sort, page, pageSize);

            var appointments = pagedAppointments.Items;
            var patientIds = appointments
                .Select(a => a.PatientId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();
            var doctorIds = appointments
                .Select(a => a.DoctorId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();

            var patients = patientIds.Count == 0
                ? new List<Patient>()
                : await Patients.Find(Builders<Patient>.Filter.In(p => p.Id, patientIds)).ToListAsync();
            var doctors = doctorIds.Count == 0
                ? new List<Doctor>()
                : await Doctors.Find(Builders<Doctor>.Filter.In(d => d.Id, doctorIds)).ToListAsync();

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
                    DurationMinutes = AppointmentViewModel.NormalizeDuration(a.DurationMinutes),
                    Reason = a.Reason,
                    Status = string.IsNullOrWhiteSpace(a.Status) ? "Scheduled" : a.Status
                };
            }).ToList();

            ViewData["Status"] = normalizedStatus;
            return View(pagedAppointments.Map(rows));
        }

        [HttpGet]
        public async Task<IActionResult> GetBookedSlots(string? doctorId, string? date, string? excludeId = null)
        {
            if (string.IsNullOrWhiteSpace(doctorId) || !ObjectId.TryParse(doctorId, out _))
            {
                return BadRequest(new { error = "A valid doctor is required." });
            }

            if (!DateTime.TryParseExact(date?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var selectedDate))
            {
                return BadRequest(new { error = "A valid date in yyyy-MM-dd format is required." });
            }

            var doctorExists = await Doctors.Find(d => d.Id == doctorId).AnyAsync();
            if (!doctorExists)
            {
                return NotFound(new { error = "Doctor was not found." });
            }

            var dayStartLocal = DateTime.SpecifyKind(selectedDate.Date, DateTimeKind.Local);
            var dayStartUtc = dayStartLocal.ToUniversalTime();
            var dayEndUtc = dayStartLocal.AddDays(1).ToUniversalTime();
            var filter = Builders<Appointment>.Filter.Eq(a => a.DoctorId, doctorId)
                & Builders<Appointment>.Filter.Ne(a => a.Status, "Cancelled")
                & Builders<Appointment>.Filter.Gte(a => a.AppointmentDate, dayStartUtc)
                & Builders<Appointment>.Filter.Lt(a => a.AppointmentDate, dayEndUtc);

            if (!string.IsNullOrWhiteSpace(excludeId) && ObjectId.TryParse(excludeId, out _))
            {
                filter &= Builders<Appointment>.Filter.Ne(a => a.Id, excludeId);
            }

            var appointments = await Appointments
                .Find(filter)
                .SortBy(a => a.AppointmentDate)
                .ToListAsync();

            var bookedSlots = appointments.Select(a =>
            {
                var localStart = a.AppointmentDate.ToLocalTime();
                var durationMinutes = AppointmentViewModel.NormalizeDuration(a.DurationMinutes);
                var localEnd = localStart.AddMinutes(durationMinutes);
                return new
                {
                    id = a.Id,
                    status = string.IsNullOrWhiteSpace(a.Status) ? "Scheduled" : a.Status,
                    start = localStart.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                    end = localEnd.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture),
                    startTime = localStart.ToString("HH:mm", CultureInfo.InvariantCulture),
                    endTime = localEnd.ToString("HH:mm", CultureInfo.InvariantCulture),
                    durationMinutes
                };
            }).ToList();

            return Json(new
            {
                doctorId,
                date = selectedDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                bookedSlots
            });
        }

        [Authorize(Roles = "Admin,Receptionist")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateSelectionsAsync();
            return View(new AppointmentViewModel
            {
                AppointmentDate = GetDefaultAppointmentTime(),
                DurationMinutes = AppointmentViewModel.DefaultDurationMinutes
            });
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
            var conflict = await FindConflictingAppointmentAsync(model.DoctorId, appointmentDateUtc, model.DurationMinutes);
            if (conflict != null)
            {
                ModelState.AddModelError(nameof(model.AppointmentDate), BuildConflictMessage(conflict));
                await PopulateSelectionsAsync();
                return View(model);
            }

            var appointment = new Appointment
            {
                Id = ObjectId.GenerateNewId().ToString(),
                PatientId = model.PatientId,
                DoctorId = model.DoctorId,
                AppointmentDate = appointmentDateUtc,
                DurationMinutes = model.DurationMinutes,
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

            await PopulateSelectionsAsync(appointment.DoctorId);
            var model = new AppointmentViewModel
            {
                Id = appointment.Id,
                PatientId = appointment.PatientId,
                DoctorId = appointment.DoctorId,
                AppointmentDate = appointment.AppointmentDate.ToLocalTime(),
                DurationMinutes = AppointmentViewModel.NormalizeDuration(appointment.DurationMinutes),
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

            var existing = await FindAppointmentAsync(id);
            if (existing == null)
            {
                TempData["Error"] = "Appointment not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid || !await ValidateReferencesAsync(model, existing.DoctorId))
            {
                model.Id = id;
                await PopulateSelectionsAsync(existing.DoctorId);
                return View(model);
            }

            var appointmentDateUtc = ToUtc(model.AppointmentDate!.Value);
            var conflict = await FindConflictingAppointmentAsync(model.DoctorId, appointmentDateUtc, model.DurationMinutes, existing.Id);
            if (conflict != null)
            {
                ModelState.AddModelError(nameof(model.AppointmentDate), BuildConflictMessage(conflict));
                model.Id = id;
                await PopulateSelectionsAsync(existing.DoctorId);
                return View(model);
            }

            existing.PatientId = model.PatientId;
            existing.DoctorId = model.DoctorId;
            existing.AppointmentDate = appointmentDateUtc;
            existing.DurationMinutes = model.DurationMinutes;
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

            if (!string.Equals(newStatus, "Cancelled", StringComparison.Ordinal))
            {
                var conflict = await FindConflictingAppointmentAsync(
                    appointment.DoctorId,
                    appointment.AppointmentDate,
                    AppointmentViewModel.NormalizeDuration(appointment.DurationMinutes),
                    appointment.Id);

                if (conflict != null)
                {
                    TempData["Error"] = $"Cannot update this appointment because the doctor already has an appointment from {FormatAppointmentRange(conflict)}.";
                    return RedirectToAction(nameof(Index));
                }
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

        private async Task<bool> ValidateReferencesAsync(AppointmentViewModel model, string? allowedUnavailableDoctorId = null)
        {
            if (string.IsNullOrWhiteSpace(model.PatientId) ||
                !ObjectId.TryParse(model.PatientId, out _) ||
                !await Patients.Find(p => p.Id == model.PatientId).AnyAsync())
            {
                ModelState.AddModelError(nameof(model.PatientId), "Selected patient was not found.");
            }

            if (string.IsNullOrWhiteSpace(model.DoctorId) || !ObjectId.TryParse(model.DoctorId, out _))
            {
                ModelState.AddModelError(nameof(model.DoctorId), "Selected doctor was not found.");
            }
            else
            {
                var doctor = await Doctors.Find(d => d.Id == model.DoctorId).FirstOrDefaultAsync();
                if (doctor == null)
                {
                    ModelState.AddModelError(nameof(model.DoctorId), "Selected doctor was not found.");
                }
                else if (!doctor.IsAvailable &&
                         !string.Equals(model.DoctorId, allowedUnavailableDoctorId, StringComparison.Ordinal))
                {
                    ModelState.AddModelError(nameof(model.DoctorId), "Selected doctor is currently unavailable. Please choose an available doctor.");
                }
            }

            return ModelState.IsValid;
        }

        private async Task PopulateSelectionsAsync(string? currentDoctorId = null)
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

            var availableDoctors = doctors.Where(d => d.IsAvailable).ToList();
            var selectableDoctors = availableDoctors;
            if (!string.IsNullOrWhiteSpace(currentDoctorId))
            {
                var currentDoctor = doctors.FirstOrDefault(d =>
                    string.Equals(d.Id, currentDoctorId, StringComparison.Ordinal));
                if (currentDoctor != null && !currentDoctor.IsAvailable)
                {
                    selectableDoctors = availableDoctors.Append(currentDoctor).ToList();
                }
            }

            var doctorOptions = new List<SelectListItem>
            {
                new("Select doctor", string.Empty)
            };
            doctorOptions.AddRange(selectableDoctors.Select(d => new SelectListItem(
                d.IsAvailable
                    ? $"{d.FullName} — {d.Specialization}"
                    : $"{d.FullName} — {d.Specialization} (Unavailable — current doctor)",
                d.Id)));

            ViewBag.Patients = patientOptions;
            ViewBag.Doctors = doctorOptions;
            ViewBag.PatientCount = patients.Count;
            ViewBag.DoctorCount = selectableDoctors.Count;
        }

        private async Task<Appointment?> FindConflictingAppointmentAsync(
            string doctorId,
            DateTime startUtc,
            int durationMinutes,
            string? excludeAppointmentId = null)
        {
            var normalizedDuration = AppointmentViewModel.NormalizeDuration(durationMinutes);
            var endUtc = startUtc.AddMinutes(normalizedDuration);
            var earliestCandidateStartUtc = startUtc.AddMinutes(-AppointmentViewModel.MaxDurationMinutes);
            var filter = Builders<Appointment>.Filter.Eq(a => a.DoctorId, doctorId)
                & Builders<Appointment>.Filter.Ne(a => a.Status, "Cancelled")
                & Builders<Appointment>.Filter.Gte(a => a.AppointmentDate, earliestCandidateStartUtc)
                & Builders<Appointment>.Filter.Lt(a => a.AppointmentDate, endUtc);

            if (!string.IsNullOrWhiteSpace(excludeAppointmentId))
            {
                filter &= Builders<Appointment>.Filter.Ne(a => a.Id, excludeAppointmentId);
            }

            var candidates = await Appointments
                .Find(filter)
                .SortBy(a => a.AppointmentDate)
                .ToListAsync();

            foreach (var existing in candidates)
            {
                var existingStart = existing.AppointmentDate;
                var existingEnd = existingStart.AddMinutes(
                    AppointmentViewModel.NormalizeDuration(existing.DurationMinutes));

                if (existingStart < endUtc && startUtc < existingEnd)
                {
                    return existing;
                }
            }

            return null;
        }

        private static string FormatAppointmentRange(Appointment appointment)
        {
            var start = appointment.AppointmentDate.ToLocalTime();
            var end = start.AddMinutes(AppointmentViewModel.NormalizeDuration(appointment.DurationMinutes));
            var startText = start.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture);
            var endText = start.Date == end.Date
                ? end.ToString("hh:mm tt", CultureInfo.InvariantCulture)
                : end.ToString("dd MMM yyyy, hh:mm tt", CultureInfo.InvariantCulture);
            return $"{startText} to {endText}";
        }

        private static string BuildConflictMessage(Appointment conflict)
        {
            return $"This doctor already has an appointment from {FormatAppointmentRange(conflict)}. Please choose a different time or duration.";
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
