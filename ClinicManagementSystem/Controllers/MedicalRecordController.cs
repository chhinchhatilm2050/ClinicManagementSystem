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
    [Authorize(Roles = "Admin,Doctor,Cashier")]
    public class MedicalRecordController : Controller
    {
        private readonly MongoDbService _db;

        public MedicalRecordController(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<MedicalRecord> MedicalRecords => _db.GetCollection<MedicalRecord>("medical_records");
        private IMongoCollection<Patient> Patients => _db.GetCollection<Patient>("patients");
        private IMongoCollection<Doctor> Doctors => _db.GetCollection<Doctor>("doctors");
        private IMongoCollection<Appointment> Appointments => _db.GetCollection<Appointment>("appointments");
        private IMongoCollection<Medicine> Medicines => _db.GetCollection<Medicine>("medicines");
        private IMongoCollection<Invoice> Invoices => _db.GetCollection<Invoice>("invoices");

        public async Task<IActionResult> Index(int? page, int? pageSize)
        {
            var sort = Builders<MedicalRecord>.Sort
                .Descending(r => r.CreatedAt)
                .Ascending(r => r.Id);
            var pagedRecords = await PaginationService.GetPagedAsync(
                MedicalRecords,
                FilterDefinition<MedicalRecord>.Empty,
                sort,
                page,
                pageSize);

            var records = pagedRecords.Items;
            var patientIds = records
                .Select(r => r.PatientId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();
            var doctorIds = records
                .Select(r => r.DoctorId)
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
            var doctorNames = doctors.ToDictionary(d => d.Id, d => d.FullName);

            var rows = records.Select(r => new MedicalRecordListItemViewModel
            {
                Id = r.Id,
                PatientName = patientNames.TryGetValue(r.PatientId, out var patientName) ? patientName : "Unknown patient",
                DoctorName = doctorNames.TryGetValue(r.DoctorId, out var doctorName) ? doctorName : "Unknown doctor",
                Diagnosis = r.Diagnosis,
                CreatedAt = r.CreatedAt,
                PrescriptionCount = r.Prescriptions?.Count ?? 0
            }).ToList();

            return View(pagedRecords.Map(rows));
        }

        [Authorize(Roles = "Admin,Doctor")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateSelectionsAsync();
            return View(new MedicalRecordViewModel());
        }

        [Authorize(Roles = "Admin,Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicalRecordViewModel model)
        {
            var patients = await Patients.Find(_ => true).ToListAsync();
            var doctors = await Doctors.Find(_ => true).ToListAsync();
            var appointments = await Appointments.Find(_ => true).ToListAsync();
            var medicines = await Medicines.Find(_ => true).SortBy(m => m.Name).ToListAsync();

            var patientsById = patients.ToDictionary(p => p.Id);
            var doctorsById = doctors.ToDictionary(d => d.Id);
            var appointmentsById = appointments.ToDictionary(a => a.Id);
            var medicinesById = medicines.ToDictionary(m => m.Id);

            ValidateRecordLinks(model, patientsById, doctorsById, appointmentsById);

            var prescriptionResult = BuildPrescriptionItems(model, medicinesById);
            model.Prescriptions = prescriptionResult.KeptRows;

            if (!ModelState.IsValid)
            {
                await PopulateSelectionsAsync();
                return View(model);
            }

            var deducted = new List<(string MedicineId, int Quantity)>();
            foreach (var request in prescriptionResult.RequestedByMedicine)
            {
                var filter = Builders<Medicine>.Filter.And(
                    Builders<Medicine>.Filter.Eq(m => m.Id, request.Key),
                    Builders<Medicine>.Filter.Gte(m => m.StockQuantity, request.Value));
                var update = Builders<Medicine>.Update.Inc(m => m.StockQuantity, -request.Value);
                var result = await Medicines.UpdateOneAsync(filter, update);

                if (result.ModifiedCount == 0)
                {
                    foreach (var item in deducted)
                    {
                        await Medicines.UpdateOneAsync(
                            m => m.Id == item.MedicineId,
                            Builders<Medicine>.Update.Inc(m => m.StockQuantity, item.Quantity));
                    }

                    ModelState.AddModelError(string.Empty, $"Insufficient stock for {medicinesById[request.Key].Name} while saving. Please review the prescription quantities.");
                    await PopulateSelectionsAsync();
                    return View(model);
                }

                deducted.Add((request.Key, request.Value));
            }

            var record = new MedicalRecord
            {
                Id = ObjectId.GenerateNewId().ToString(),
                PatientId = model.PatientId,
                DoctorId = model.DoctorId,
                AppointmentId = model.AppointmentId,
                Symptoms = model.Symptoms.Trim(),
                Diagnosis = model.Diagnosis.Trim(),
                Notes = model.Notes?.Trim() ?? string.Empty,
                Prescriptions = prescriptionResult.Items,
                CreatedAt = DateTime.UtcNow
            };

            try
            {
                await MedicalRecords.InsertOneAsync(record);
            }
            catch
            {
                foreach (var item in deducted)
                {
                    await Medicines.UpdateOneAsync(
                        m => m.Id == item.MedicineId,
                        Builders<Medicine>.Update.Inc(m => m.StockQuantity, item.Quantity));
                }

                throw;
            }

            var patientName = patientsById.TryGetValue(record.PatientId, out var patient) ? patient.FullName : "patient";
            TempData["Success"] = $"Medical record for \"{patientName}\" was created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Doctor")]
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var record = await FindMedicalRecordAsync(id);
            if (record == null)
            {
                TempData["Error"] = "Medical record not found.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateSelectionsAsync();
            var model = new MedicalRecordViewModel
            {
                Id = record.Id,
                PatientId = record.PatientId,
                DoctorId = record.DoctorId,
                AppointmentId = record.AppointmentId,
                Symptoms = record.Symptoms,
                Diagnosis = record.Diagnosis,
                Notes = record.Notes,
                Prescriptions = (record.Prescriptions ?? new List<PrescriptionItem>())
                    .Select((item, index) => new PrescriptionRowViewModel
                    {
                        RowKey = index.ToString(),
                        MedicineId = item.MedicineId,
                        Dosage = item.Dosage,
                        Quantity = item.Quantity > 0 ? item.Quantity : 1,
                        MedicineName = item.MedicineName,
                        UnitPrice = item.UnitPrice,
                        Subtotal = item.Subtotal
                    }).ToList()
            };

            return View(model);
        }

        [Authorize(Roles = "Admin,Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, MedicalRecordViewModel model)
        {
            var existing = await FindMedicalRecordAsync(id);
            if (existing == null)
            {
                TempData["Error"] = "Medical record not found.";
                return RedirectToAction(nameof(Index));
            }

            model.Id = id;

            var patients = await Patients.Find(_ => true).ToListAsync();
            var doctors = await Doctors.Find(_ => true).ToListAsync();
            var appointments = await Appointments.Find(_ => true).ToListAsync();
            var medicines = await Medicines.Find(_ => true).SortBy(m => m.Name).ToListAsync();

            var patientsById = patients.ToDictionary(p => p.Id);
            var doctorsById = doctors.ToDictionary(d => d.Id);
            var appointmentsById = appointments.ToDictionary(a => a.Id);
            var medicinesById = medicines.ToDictionary(m => m.Id);

            ValidateRecordLinks(model, patientsById, doctorsById, appointmentsById);

            var oldByMedicine = SumPrescriptionsByMedicine(existing.Prescriptions);
            var prescriptionResult = BuildPrescriptionItems(model, medicinesById, oldByMedicine);
            model.Prescriptions = prescriptionResult.KeptRows;

            if (!ModelState.IsValid)
            {
                await PopulateSelectionsAsync();
                return View(model);
            }

            var medicineIds = oldByMedicine.Keys
                .Union(prescriptionResult.RequestedByMedicine.Keys)
                .Distinct()
                .ToList();

            var adjustments = medicineIds
                .Select(medicineId => (
                    MedicineId: medicineId,
                    Delta: GetQuantity(oldByMedicine, medicineId) - GetQuantity(prescriptionResult.RequestedByMedicine, medicineId)))
                .Where(adjustment => adjustment.Delta != 0)
                .OrderByDescending(adjustment => adjustment.Delta)
                .ToList();

            var appliedAdjustments = new List<(string MedicineId, int Delta)>();
            foreach (var adjustment in adjustments)
            {
                if (!medicinesById.TryGetValue(adjustment.MedicineId, out var medicine))
                {
                    continue;
                }

                var filter = Builders<Medicine>.Filter.Eq(m => m.Id, adjustment.MedicineId);
                if (adjustment.Delta < 0)
                {
                    filter = Builders<Medicine>.Filter.And(
                        filter,
                        Builders<Medicine>.Filter.Gte(m => m.StockQuantity, -adjustment.Delta));
                }

                var updateResult = await Medicines.UpdateOneAsync(
                    filter,
                    Builders<Medicine>.Update.Inc(m => m.StockQuantity, adjustment.Delta));

                if (updateResult.ModifiedCount == 0)
                {
                    await RollbackStockAdjustmentsAsync(appliedAdjustments);
                    ModelState.AddModelError(string.Empty, $"Insufficient stock for {medicine.Name} while saving. Please review the prescription quantities.");
                    await PopulateSelectionsAsync();
                    return View(model);
                }

                appliedAdjustments.Add(adjustment);
            }

            var updatedRecord = new MedicalRecord
            {
                Id = existing.Id,
                PatientId = model.PatientId,
                DoctorId = model.DoctorId,
                AppointmentId = model.AppointmentId,
                Symptoms = model.Symptoms.Trim(),
                Diagnosis = model.Diagnosis.Trim(),
                Notes = model.Notes?.Trim() ?? string.Empty,
                Prescriptions = prescriptionResult.Items,
                CreatedAt = existing.CreatedAt
            };

            var medicineTotal = prescriptionResult.Items.Sum(p => p.Subtotal);
            try
            {
                await MedicalRecords.ReplaceOneAsync(r => r.Id == id, updatedRecord);

                var linkedInvoices = await Invoices.Find(i => i.MedicalRecordId == id).ToListAsync();
                foreach (var invoice in linkedInvoices)
                {
                    await Invoices.UpdateOneAsync(
                        i => i.Id == invoice.Id,
                        Builders<Invoice>.Update
                            .Set(i => i.PatientId, updatedRecord.PatientId)
                            .Set(i => i.AppointmentId, updatedRecord.AppointmentId)
                            .Set(i => i.MedicineTotal, medicineTotal)
                            .Set(i => i.GrandTotal, invoice.ConsultationFee + medicineTotal - invoice.Discount));
                }
            }
            catch
            {
                await MedicalRecords.ReplaceOneAsync(r => r.Id == id, existing);
                await RollbackStockAdjustmentsAsync(appliedAdjustments);
                throw;
            }

            var patientName = patientsById.TryGetValue(updatedRecord.PatientId, out var patient) ? patient.FullName : "patient";
            TempData["Success"] = $"Medical record for \"{patientName}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin,Doctor")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var record = await FindMedicalRecordAsync(id);
            if (record == null)
            {
                TempData["Error"] = "Medical record not found.";
                return RedirectToAction(nameof(Index));
            }

            var restoredByMedicine = new List<(string MedicineId, int Quantity)>();
            var linkedInvoices = await Invoices.Find(i => i.MedicalRecordId == id).ToListAsync();
            var unlinkedInvoiceIds = new List<string>();

            try
            {
                foreach (var prescription in (record.Prescriptions ?? new List<PrescriptionItem>())
                             .Where(p => !string.IsNullOrWhiteSpace(p.MedicineId) && p.Quantity > 0)
                             .GroupBy(p => p.MedicineId))
                {
                    var quantity = prescription.Sum(p => p.Quantity);
                    if (!ObjectId.TryParse(prescription.Key, out _))
                    {
                        continue;
                    }

                    var updateResult = await Medicines.UpdateOneAsync(
                        m => m.Id == prescription.Key,
                        Builders<Medicine>.Update.Inc(m => m.StockQuantity, quantity));

                    if (updateResult.MatchedCount > 0)
                    {
                        restoredByMedicine.Add((prescription.Key, quantity));
                    }
                }

                foreach (var invoice in linkedInvoices)
                {
                    await Invoices.UpdateOneAsync(
                        i => i.Id == invoice.Id,
                        Builders<Invoice>.Update.Set(i => i.MedicalRecordId, (string?)null));
                    unlinkedInvoiceIds.Add(invoice.Id);
                }

                await MedicalRecords.DeleteOneAsync(r => r.Id == id);
            }
            catch
            {
                foreach (var item in restoredByMedicine)
                {
                    await Medicines.UpdateOneAsync(
                        m => m.Id == item.MedicineId,
                        Builders<Medicine>.Update.Inc(m => m.StockQuantity, -item.Quantity));
                }

                foreach (var invoiceId in unlinkedInvoiceIds)
                {
                    await Invoices.UpdateOneAsync(
                        i => i.Id == invoiceId,
                        Builders<Invoice>.Update.Set(i => i.MedicalRecordId, id));
                }

                throw;
            }

            TempData["Success"] = $"Medical record \"{record.Diagnosis}\" was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var record = await FindMedicalRecordAsync(id);
            if (record == null)
            {
                TempData["Error"] = "Medical record not found.";
                return RedirectToAction(nameof(Index));
            }

            var patient = ObjectId.TryParse(record.PatientId, out _)
                ? await Patients.Find(p => p.Id == record.PatientId).FirstOrDefaultAsync()
                : null;
            var doctor = ObjectId.TryParse(record.DoctorId, out _)
                ? await Doctors.Find(d => d.Id == record.DoctorId).FirstOrDefaultAsync()
                : null;
            var appointment = ObjectId.TryParse(record.AppointmentId, out _)
                ? await Appointments.Find(a => a.Id == record.AppointmentId).FirstOrDefaultAsync()
                : null;

            var viewModel = new MedicalRecordDetailsViewModel
            {
                Record = record,
                Patient = patient,
                Doctor = doctor,
                Appointment = appointment
            };

            return View(viewModel);
        }

        private void ValidateRecordLinks(
            MedicalRecordViewModel model,
            IReadOnlyDictionary<string, Patient> patientsById,
            IReadOnlyDictionary<string, Doctor> doctorsById,
            IReadOnlyDictionary<string, Appointment> appointmentsById)
        {
            if (string.IsNullOrWhiteSpace(model.PatientId) || !patientsById.ContainsKey(model.PatientId))
            {
                ModelState.AddModelError(nameof(model.PatientId), "Selected patient was not found.");
            }

            if (string.IsNullOrWhiteSpace(model.DoctorId) || !doctorsById.ContainsKey(model.DoctorId))
            {
                ModelState.AddModelError(nameof(model.DoctorId), "Selected doctor was not found.");
            }

            if (string.IsNullOrWhiteSpace(model.AppointmentId) || !appointmentsById.TryGetValue(model.AppointmentId, out var appointment))
            {
                ModelState.AddModelError(nameof(model.AppointmentId), "Selected appointment was not found.");
            }
            else
            {
                if (!string.Equals(appointment.PatientId, model.PatientId, StringComparison.Ordinal))
                {
                    ModelState.AddModelError(nameof(model.AppointmentId), "Selected appointment does not belong to the selected patient.");
                }

                if (!string.Equals(appointment.DoctorId, model.DoctorId, StringComparison.Ordinal))
                {
                    ModelState.AddModelError(nameof(model.AppointmentId), "Selected appointment does not belong to the selected doctor.");
                }
            }
        }

        private PrescriptionBuildResult BuildPrescriptionItems(
            MedicalRecordViewModel model,
            IReadOnlyDictionary<string, Medicine> medicinesById,
            IReadOnlyDictionary<string, int>? previouslyDeductedByMedicine = null)
        {
            var result = new PrescriptionBuildResult();
            var submittedRows = model.Prescriptions ?? new List<PrescriptionRowViewModel>();

            for (var i = 0; i < submittedRows.Count; i++)
            {
                var row = submittedRows[i];
                var hasMedicine = !string.IsNullOrWhiteSpace(row.MedicineId);
                var hasDosage = !string.IsNullOrWhiteSpace(row.Dosage);

                if (!hasMedicine && !hasDosage)
                {
                    continue;
                }

                result.KeptRows.Add(row);

                if (!hasMedicine)
                {
                    ModelState.AddModelError(string.Empty, $"Prescription row {i + 1}: please select a medicine or remove the row.");
                    continue;
                }

                if (!medicinesById.TryGetValue(row.MedicineId, out var medicine))
                {
                    ModelState.AddModelError(string.Empty, $"Prescription row {i + 1}: selected medicine was not found.");
                    continue;
                }

                if (!hasDosage)
                {
                    ModelState.AddModelError(string.Empty, $"Prescription row {i + 1}: dosage is required for {medicine.Name}.");
                }

                if (row.Quantity < 1)
                {
                    ModelState.AddModelError(string.Empty, $"Prescription row {i + 1}: quantity must be at least 1.");
                }
                else if (row.Quantity > 100000)
                {
                    ModelState.AddModelError(string.Empty, $"Prescription row {i + 1}: quantity cannot exceed 100,000.");
                }

                var requestedQuantity = Math.Max(row.Quantity, 0);
                result.RequestedByMedicine.TryGetValue(medicine.Id, out var existingQuantity);
                result.RequestedByMedicine[medicine.Id] = existingQuantity + requestedQuantity;

                var unitPrice = decimal.Round(medicine.UnitPrice, 2, MidpointRounding.AwayFromZero);
                result.Items.Add(new PrescriptionItem
                {
                    MedicineId = medicine.Id,
                    MedicineName = medicine.Name,
                    Dosage = row.Dosage?.Trim() ?? string.Empty,
                    Quantity = row.Quantity,
                    UnitPrice = unitPrice,
                    Subtotal = decimal.Round(unitPrice * row.Quantity, 2, MidpointRounding.AwayFromZero)
                });
            }

            foreach (var request in result.RequestedByMedicine)
            {
                var medicine = medicinesById[request.Key];
                var previouslyDeducted = 0;
                previouslyDeductedByMedicine?.TryGetValue(request.Key, out previouslyDeducted);
                var available = medicine.StockQuantity + previouslyDeducted;

                if (request.Value > available)
                {
                    ModelState.AddModelError(string.Empty, $"Insufficient stock for {medicine.Name}. Available: {available}, requested: {request.Value}.");
                }
            }

            return result;
        }

        private static Dictionary<string, int> SumPrescriptionsByMedicine(IEnumerable<PrescriptionItem>? prescriptions)
        {
            return (prescriptions ?? Enumerable.Empty<PrescriptionItem>())
                .Where(p => !string.IsNullOrWhiteSpace(p.MedicineId) && p.Quantity > 0)
                .GroupBy(p => p.MedicineId)
                .ToDictionary(group => group.Key, group => group.Sum(p => p.Quantity));
        }

        private static int GetQuantity(IReadOnlyDictionary<string, int> quantities, string medicineId)
        {
            return quantities.TryGetValue(medicineId, out var quantity) ? quantity : 0;
        }

        private async Task RollbackStockAdjustmentsAsync(IEnumerable<(string MedicineId, int Delta)> adjustments)
        {
            foreach (var adjustment in adjustments.Reverse())
            {
                await Medicines.UpdateOneAsync(
                    m => m.Id == adjustment.MedicineId,
                    Builders<Medicine>.Update.Inc(m => m.StockQuantity, -adjustment.Delta));
            }
        }

        private sealed class PrescriptionBuildResult
        {
            public List<PrescriptionRowViewModel> KeptRows { get; } = new();
            public List<PrescriptionItem> Items { get; } = new();
            public Dictionary<string, int> RequestedByMedicine { get; } = new();
        }

        private async Task PopulateSelectionsAsync()
        {
            var patients = await Patients.Find(_ => true).SortBy(p => p.FullName).ToListAsync();
            var doctors = await Doctors.Find(_ => true).SortBy(d => d.FullName).ToListAsync();
            var appointments = await Appointments.Find(_ => true).SortByDescending(a => a.AppointmentDate).ToListAsync();
            var medicines = await Medicines.Find(_ => true).SortBy(m => m.Name).ToListAsync();

            var patientNames = patients.ToDictionary(p => p.Id, p => p.FullName);
            var doctorNames = doctors.ToDictionary(d => d.Id, d => d.FullName);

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
                d.IsAvailable ? $"{d.FullName} — {d.Specialization}" : $"{d.FullName} — {d.Specialization} (Unavailable)",
                d.Id)));

            var appointmentOptions = appointments.Select(a =>
            {
                var patientName = patientNames.TryGetValue(a.PatientId, out var pName) ? pName : "Unknown patient";
                var doctorName = doctorNames.TryGetValue(a.DoctorId, out var dName) ? dName : "Unknown doctor";
                var localDate = a.AppointmentDate.ToLocalTime();
                var status = string.IsNullOrWhiteSpace(a.Status) ? "Scheduled" : a.Status;
                return new AppointmentOptionViewModel
                {
                    Id = a.Id,
                    PatientId = a.PatientId,
                    DoctorId = a.DoctorId,
                    Label = $"{localDate:dd MMM yyyy, hh:mm tt} — {patientName} with {doctorName} ({status})"
                };
            }).ToList();

            ViewBag.Patients = patientOptions;
            ViewBag.Doctors = doctorOptions;
            ViewBag.Appointments = appointmentOptions;
            ViewData["Medicines"] = medicines;
            ViewBag.PatientCount = patients.Count;
            ViewBag.DoctorCount = doctors.Count;
            ViewBag.AppointmentCount = appointments.Count;
        }

        private async Task<MedicalRecord?> FindMedicalRecordAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            return await MedicalRecords.Find(r => r.Id == id).FirstOrDefaultAsync();
        }
    }
}
