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
    [Authorize(Roles = "Admin,Cashier")]
    public class InvoiceController : Controller
    {
        private readonly MongoDbService _db;

        public InvoiceController(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<Invoice> Invoices => _db.GetCollection<Invoice>("invoices");
        private IMongoCollection<Patient> Patients => _db.GetCollection<Patient>("patients");
        private IMongoCollection<Doctor> Doctors => _db.GetCollection<Doctor>("doctors");
        private IMongoCollection<Appointment> Appointments => _db.GetCollection<Appointment>("appointments");
        private IMongoCollection<MedicalRecord> MedicalRecords => _db.GetCollection<MedicalRecord>("medical_records");

        public async Task<IActionResult> Index(string? status, int? page, int? pageSize)
        {
            var normalizedStatus = InvoiceViewModel.Statuses.FirstOrDefault(s =>
                string.Equals(s, status?.Trim(), StringComparison.OrdinalIgnoreCase));
            var filter = normalizedStatus == null
                ? FilterDefinition<Invoice>.Empty
                : Builders<Invoice>.Filter.Eq(i => i.Status, normalizedStatus);
            var sort = Builders<Invoice>.Sort
                .Descending(i => i.CreatedAt)
                .Ascending(i => i.Id);
            var pagedInvoices = await PaginationService.GetPagedAsync(Invoices, filter, sort, page, pageSize);

            var invoices = pagedInvoices.Items;
            var patientIds = invoices
                .Select(i => i.PatientId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();
            var appointmentIds = invoices
                .Select(i => i.AppointmentId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();

            var patients = patientIds.Count == 0
                ? new List<Patient>()
                : await Patients.Find(Builders<Patient>.Filter.In(p => p.Id, patientIds)).ToListAsync();
            var appointments = appointmentIds.Count == 0
                ? new List<Appointment>()
                : await Appointments.Find(Builders<Appointment>.Filter.In(a => a.Id, appointmentIds)).ToListAsync();
            var doctorIds = appointments
                .Select(a => a.DoctorId)
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Distinct()
                .ToList();
            var doctors = doctorIds.Count == 0
                ? new List<Doctor>()
                : await Doctors.Find(Builders<Doctor>.Filter.In(d => d.Id, doctorIds)).ToListAsync();

            var patientNames = patients.ToDictionary(p => p.Id, p => p.FullName);
            var appointmentsById = appointments.ToDictionary(a => a.Id);
            var doctorNames = doctors.ToDictionary(d => d.Id, d => d.FullName);

            var rows = invoices.Select(invoice =>
            {
                var appointmentText = "Appointment not found";
                if (!string.IsNullOrWhiteSpace(invoice.AppointmentId) &&
                    appointmentsById.TryGetValue(invoice.AppointmentId, out var appointment))
                {
                    var doctorName = doctorNames.TryGetValue(appointment.DoctorId, out var name) ? name : "Unknown doctor";
                    appointmentText = $"{appointment.AppointmentDate.ToLocalTime():dd MMM yyyy, hh:mm tt} · {doctorName}";
                }

                return new InvoiceListItemViewModel
                {
                    Id = invoice.Id,
                    InvoiceNumber = BuildInvoiceNumber(invoice),
                    PatientName = patientNames.TryGetValue(invoice.PatientId, out var patientName) ? patientName : "Unknown patient",
                    AppointmentText = appointmentText,
                    MedicineTotal = invoice.MedicineTotal,
                    GrandTotal = invoice.GrandTotal,
                    Status = string.IsNullOrWhiteSpace(invoice.Status) ? "Unpaid" : invoice.Status,
                    CreatedAt = invoice.CreatedAt
                };
            }).ToList();

            ViewData["Status"] = normalizedStatus;
            return View(pagedInvoices.Map(rows));
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateSelectionsAsync();
            return View(new InvoiceViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(InvoiceViewModel model)
        {
            await ValidateInvoiceModelAsync(model);

            if (!ModelState.IsValid)
            {
                await PopulateSelectionsAsync();
                return View(model);
            }

            var invoice = new Invoice
            {
                Id = ObjectId.GenerateNewId().ToString(),
                PatientId = model.PatientId,
                AppointmentId = model.AppointmentId,
                MedicalRecordId = model.MedicalRecordId,
                ConsultationFee = model.ConsultationFee,
                MedicineTotal = model.MedicineTotal,
                Discount = model.Discount,
                GrandTotal = model.GrandTotal,
                Status = "Unpaid",
                PaidAt = null,
                CreatedAt = DateTime.UtcNow
            };

            await Invoices.InsertOneAsync(invoice);
            var invoiceNumber = BuildInvoiceNumber(invoice);
            TempData["Success"] = $"Invoice {invoiceNumber} was created successfully.";
            return RedirectToAction(nameof(Details), new { id = invoice.Id });
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var invoice = await FindInvoiceAsync(id);
            if (invoice == null)
            {
                TempData["Error"] = "Invoice not found.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateSelectionsAsync();
            var model = new InvoiceViewModel
            {
                Id = invoice.Id,
                PatientId = invoice.PatientId,
                AppointmentId = invoice.AppointmentId,
                MedicalRecordId = invoice.MedicalRecordId,
                ConsultationFee = invoice.ConsultationFee,
                MedicineTotal = invoice.MedicineTotal,
                Discount = invoice.Discount,
                GrandTotal = invoice.GrandTotal
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, InvoiceViewModel model)
        {
            var invoice = await FindInvoiceAsync(id);
            if (invoice == null)
            {
                TempData["Error"] = "Invoice not found.";
                return RedirectToAction(nameof(Index));
            }

            model.Id = id;
            await ValidateInvoiceModelAsync(model);

            if (!ModelState.IsValid)
            {
                await PopulateSelectionsAsync();
                return View(model);
            }

            var invoiceNumber = BuildInvoiceNumber(invoice);
            var updateResult = await Invoices.UpdateOneAsync(
                i => i.Id == id,
                Builders<Invoice>.Update
                    .Set(i => i.PatientId, model.PatientId)
                    .Set(i => i.AppointmentId, model.AppointmentId)
                    .Set(i => i.MedicalRecordId, model.MedicalRecordId)
                    .Set(i => i.ConsultationFee, model.ConsultationFee)
                    .Set(i => i.MedicineTotal, model.MedicineTotal)
                    .Set(i => i.Discount, model.Discount)
                    .Set(i => i.GrandTotal, model.GrandTotal));

            if (updateResult.MatchedCount == 0)
            {
                TempData["Error"] = $"Invoice {invoiceNumber} was not found or could not be updated.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"Invoice {invoiceNumber} was updated successfully.";
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var invoice = await FindInvoiceAsync(id);
            if (invoice == null)
            {
                TempData["Error"] = "Invoice not found.";
                return RedirectToAction(nameof(Index));
            }

            var invoiceNumber = BuildInvoiceNumber(invoice);
            var result = await Invoices.DeleteOneAsync(i => i.Id == id);
            if (result.DeletedCount == 0)
            {
                TempData["Error"] = $"Invoice {invoiceNumber} could not be deleted.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"Invoice {invoiceNumber} was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var invoice = await FindInvoiceAsync(id);
            if (invoice == null)
            {
                TempData["Error"] = "Invoice not found.";
                return RedirectToAction(nameof(Index));
            }

            var patient = ObjectId.TryParse(invoice.PatientId, out _)
                ? await Patients.Find(p => p.Id == invoice.PatientId).FirstOrDefaultAsync()
                : null;

            var appointment = ObjectId.TryParse(invoice.AppointmentId, out _)
                ? await Appointments.Find(a => a.Id == invoice.AppointmentId).FirstOrDefaultAsync()
                : null;

            var doctor = appointment != null && ObjectId.TryParse(appointment.DoctorId, out _)
                ? await Doctors.Find(d => d.Id == appointment.DoctorId).FirstOrDefaultAsync()
                : null;

            var medicalRecord = !string.IsNullOrWhiteSpace(invoice.MedicalRecordId) && ObjectId.TryParse(invoice.MedicalRecordId, out _)
                ? await MedicalRecords.Find(r => r.Id == invoice.MedicalRecordId).FirstOrDefaultAsync()
                : null;

            var itemizedPrescriptions = new List<PrescriptionItem>();
            if (medicalRecord?.Prescriptions != null && medicalRecord.Prescriptions.Count > 0)
            {
                var prescriptionTotal = medicalRecord.Prescriptions.Sum(p => p.Subtotal);
                if (Math.Abs(prescriptionTotal - invoice.MedicineTotal) < 0.005m)
                {
                    itemizedPrescriptions = medicalRecord.Prescriptions;
                }
            }

            var viewModel = new InvoiceDetailsViewModel
            {
                Invoice = invoice,
                Patient = patient,
                Appointment = appointment,
                Doctor = doctor,
                MedicalRecord = medicalRecord,
                InvoiceNumber = BuildInvoiceNumber(invoice),
                ItemizedPrescriptions = itemizedPrescriptions
            };

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPaid(string id)
        {
            var invoice = await FindInvoiceAsync(id);
            if (invoice == null)
            {
                TempData["Error"] = "Invoice not found.";
                return RedirectToAction(nameof(Index));
            }

            var invoiceNumber = BuildInvoiceNumber(invoice);
            if (string.Equals(invoice.Status, "Paid", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = $"Invoice {invoiceNumber} is already marked as paid.";
                return RedirectToAction(nameof(Details), new { id });
            }

            if (string.Equals(invoice.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                TempData["Error"] = $"Invoice {invoiceNumber} is cancelled and cannot be marked as paid.";
                return RedirectToAction(nameof(Details), new { id });
            }

            var updateResult = await Invoices.UpdateOneAsync(
                i => i.Id == id && i.Status == "Unpaid",
                Builders<Invoice>.Update
                    .Set(i => i.Status, "Paid")
                    .Set(i => i.PaidAt, DateTime.UtcNow));

            if (updateResult.ModifiedCount == 0)
            {
                TempData["Error"] = $"Invoice {invoiceNumber} could not be marked as paid. Please refresh and try again.";
                return RedirectToAction(nameof(Details), new { id });
            }

            TempData["Success"] = $"Invoice {invoiceNumber} was marked as paid.";
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task ValidateInvoiceModelAsync(InvoiceViewModel model)
        {
            var patients = await Patients.Find(_ => true).ToListAsync();
            var appointments = await Appointments.Find(_ => true).ToListAsync();
            var medicalRecords = await MedicalRecords.Find(_ => true).ToListAsync();

            var patientsById = patients.ToDictionary(p => p.Id);
            var appointmentsById = appointments.ToDictionary(a => a.Id);
            var recordsById = medicalRecords.ToDictionary(r => r.Id);

            if (string.IsNullOrWhiteSpace(model.PatientId) || !patientsById.ContainsKey(model.PatientId))
            {
                ModelState.AddModelError(nameof(model.PatientId), "Selected patient was not found.");
            }

            if (string.IsNullOrWhiteSpace(model.AppointmentId) || !appointmentsById.TryGetValue(model.AppointmentId, out var appointment))
            {
                ModelState.AddModelError(nameof(model.AppointmentId), "Selected appointment was not found.");
            }
            else if (!string.Equals(appointment.PatientId, model.PatientId, StringComparison.Ordinal))
            {
                ModelState.AddModelError(nameof(model.AppointmentId), "Selected appointment does not belong to the selected patient.");
            }

            if (!string.IsNullOrWhiteSpace(model.MedicalRecordId))
            {
                if (!recordsById.TryGetValue(model.MedicalRecordId, out var medicalRecord))
                {
                    ModelState.AddModelError(nameof(model.MedicalRecordId), "Selected medical record was not found.");
                }
                else
                {
                    if (!string.Equals(medicalRecord.PatientId, model.PatientId, StringComparison.Ordinal))
                    {
                        ModelState.AddModelError(nameof(model.MedicalRecordId), "Selected medical record does not belong to the selected patient.");
                    }

                    if (!string.Equals(medicalRecord.AppointmentId, model.AppointmentId, StringComparison.Ordinal))
                    {
                        ModelState.AddModelError(nameof(model.MedicalRecordId), "Selected medical record does not belong to the selected appointment.");
                    }
                }
            }
            else
            {
                model.MedicalRecordId = null;
            }

            var consultationFee = decimal.Round(model.ConsultationFee, 2, MidpointRounding.AwayFromZero);
            var medicineTotal = decimal.Round(model.MedicineTotal, 2, MidpointRounding.AwayFromZero);
            var discount = decimal.Round(model.Discount, 2, MidpointRounding.AwayFromZero);

            if (discount > consultationFee + medicineTotal)
            {
                ModelState.AddModelError(nameof(model.Discount), "Discount cannot exceed the total of consultation fee and medicine total.");
            }

            model.ConsultationFee = consultationFee;
            model.MedicineTotal = medicineTotal;
            model.Discount = discount;
            model.GrandTotal = consultationFee + medicineTotal - discount;
        }

        private async Task PopulateSelectionsAsync()
        {
            var patients = await Patients.Find(_ => true).SortBy(p => p.FullName).ToListAsync();
            var doctors = await Doctors.Find(_ => true).ToListAsync();
            var appointments = await Appointments
                .Find(_ => true)
                .SortByDescending(a => a.AppointmentDate)
                .ToListAsync();
            var medicalRecords = await MedicalRecords
                .Find(_ => true)
                .SortByDescending(r => r.CreatedAt)
                .ToListAsync();

            var patientNames = patients.ToDictionary(p => p.Id, p => p.FullName);
            var doctorsById = doctors.ToDictionary(d => d.Id);

            var patientOptions = new List<SelectListItem>
            {
                new("Select patient", string.Empty)
            };
            patientOptions.AddRange(patients.Select(p => new SelectListItem(p.FullName, p.Id)));

            var appointmentOptions = appointments.Select(appointment =>
            {
                var patientName = patientNames.TryGetValue(appointment.PatientId, out var pName) ? pName : "Unknown patient";
                var doctorName = doctorsById.TryGetValue(appointment.DoctorId, out var doctor) ? doctor.FullName : "Unknown doctor";
                var consultationFee = doctor != null
                    ? decimal.Round(doctor.ConsultationFee, 2, MidpointRounding.AwayFromZero)
                    : 0m;
                var localDate = appointment.AppointmentDate.ToLocalTime();
                var status = string.IsNullOrWhiteSpace(appointment.Status) ? "Scheduled" : appointment.Status;

                return new AppointmentBillingOptionViewModel
                {
                    Id = appointment.Id,
                    PatientId = appointment.PatientId,
                    DoctorId = appointment.DoctorId,
                    Label = $"{localDate:dd MMM yyyy, hh:mm tt} — {patientName} with {doctorName} ({status})",
                    ConsultationFee = consultationFee
                };
            }).ToList();

            var medicalRecordOptions = medicalRecords.Select(record =>
            {
                var patientName = patientNames.TryGetValue(record.PatientId, out var pName) ? pName : "Unknown patient";
                var medicineTotal = decimal.Round(
                    record.Prescriptions?.Sum(p => p.Subtotal) ?? 0m,
                    2,
                    MidpointRounding.AwayFromZero);

                return new MedicalRecordBillingOptionViewModel
                {
                    Id = record.Id,
                    PatientId = record.PatientId,
                    AppointmentId = record.AppointmentId,
                    Label = $"{record.Diagnosis} — {patientName} — ${medicineTotal:0.00}",
                    MedicineTotal = medicineTotal
                };
            }).ToList();

            ViewBag.Patients = patientOptions;
            ViewBag.Appointments = appointmentOptions;
            ViewBag.MedicalRecords = medicalRecordOptions;
            ViewBag.PatientCount = patients.Count;
            ViewBag.DoctorCount = doctors.Count;
            ViewBag.AppointmentCount = appointments.Count;
            ViewBag.MedicalRecordCount = medicalRecords.Count;
        }

        private async Task<Invoice?> FindInvoiceAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            return await Invoices.Find(i => i.Id == id).FirstOrDefaultAsync();
        }

        private static string BuildInvoiceNumber(Invoice invoice)
        {
            var suffix = invoice.Id.Length >= 6
                ? invoice.Id[..6].ToUpperInvariant()
                : invoice.Id.ToUpperInvariant();

            return $"INV-{invoice.CreatedAt:yyyyMMdd}-{suffix}";
        }
    }
}
