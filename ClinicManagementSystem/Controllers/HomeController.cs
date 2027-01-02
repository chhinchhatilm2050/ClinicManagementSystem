using System.Diagnostics;
using System.Security.Claims;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Models.ViewModels;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Driver;

namespace ClinicManagementSystem.Controllers
{
    [Authorize]
    public class HomeController : Controller
    {
        private readonly MongoDbService _db;
        private readonly ILogger<HomeController> _logger;

        public HomeController(MongoDbService db, ILogger<HomeController> logger)
        {
            _db = db;
            _logger = logger;
        }

        private IMongoCollection<Patient> Patients => _db.GetCollection<Patient>("patients");
        private IMongoCollection<Doctor> Doctors => _db.GetCollection<Doctor>("doctors");
        private IMongoCollection<Appointment> Appointments => _db.GetCollection<Appointment>("appointments");
        private IMongoCollection<Medicine> Medicines => _db.GetCollection<Medicine>("medicines");
        private IMongoCollection<MedicalRecord> MedicalRecords => _db.GetCollection<MedicalRecord>("medical_records");
        private IMongoCollection<Invoice> Invoices => _db.GetCollection<Invoice>("invoices");
        private IMongoCollection<User> Users => _db.GetCollection<User>("users");

        public async Task<IActionResult> Index()
        {
            var localToday = DateTime.Today;
            var startUtc = TimeZoneInfo.ConvertTimeToUtc(localToday, TimeZoneInfo.Local);
            var endUtc = TimeZoneInfo.ConvertTimeToUtc(localToday.AddDays(1), TimeZoneInfo.Local);
            var role = NormalizeRole(User.FindFirstValue(ClaimTypes.Role));

            var patients = await Patients.Find(_ => true).ToListAsync();
            var doctors = await Doctors.Find(_ => true).ToListAsync();
            var users = await Users.Find(_ => true).ToListAsync();
            var todayAppointments = await Appointments
                .Find(Builders<Appointment>.Filter.Gte(a => a.AppointmentDate, startUtc) &
                      Builders<Appointment>.Filter.Lt(a => a.AppointmentDate, endUtc))
                .ToListAsync();
            var upcomingAppointments = await Appointments
                .Find(Builders<Appointment>.Filter.Gte(a => a.AppointmentDate, endUtc) &
                      Builders<Appointment>.Filter.Ne(a => a.Status, "Cancelled"))
                .SortBy(a => a.AppointmentDate)
                .ToListAsync();
            var medicines = await Medicines.Find(_ => true).ToListAsync();
            var invoices = await Invoices.Find(_ => true).ToListAsync();

            var recentAppointments = await Appointments
                .Find(_ => true)
                .SortByDescending(a => a.CreatedAt)
                .Limit(5)
                .ToListAsync();
            var recentRecords = await MedicalRecords
                .Find(_ => true)
                .SortByDescending(r => r.CreatedAt)
                .Limit(5)
                .ToListAsync();
            var totalMedicalRecords = (int)await MedicalRecords.CountDocumentsAsync(_ => true);
            var todayConsultations = (int)await MedicalRecords.CountDocumentsAsync(
                Builders<MedicalRecord>.Filter.Gte(r => r.CreatedAt, startUtc) &
                Builders<MedicalRecord>.Filter.Lt(r => r.CreatedAt, endUtc));

            var patientNames = patients
                .GroupBy(p => p.Id)
                .ToDictionary(g => g.Key, g => g.First().FullName);
            var doctorNames = doctors
                .GroupBy(d => d.Id)
                .ToDictionary(g => g.Key, g => g.First().FullName);

            string PatientName(string patientId) =>
                patientNames.TryGetValue(patientId, out var name) ? name : "Unknown patient";
            string DoctorName(string doctorId) =>
                doctorNames.TryGetValue(doctorId, out var name) ? name : "Unknown doctor";

            DashboardAppointmentViewModel BuildAppointmentItem(Appointment appointment)
            {
                var status = string.IsNullOrWhiteSpace(appointment.Status) ? "Scheduled" : appointment.Status;
                return new DashboardAppointmentViewModel
                {
                    Id = appointment.Id,
                    PatientId = appointment.PatientId,
                    PatientName = PatientName(appointment.PatientId),
                    DoctorName = DoctorName(appointment.DoctorId),
                    AppointmentDate = appointment.AppointmentDate,
                    Reason = appointment.Reason,
                    Status = status,
                    BadgeClass = AppointmentBadgeClass(status)
                };
            }

            DashboardInvoiceViewModel BuildInvoiceItem(Invoice invoice)
            {
                var status = string.IsNullOrWhiteSpace(invoice.Status) ? "Unpaid" : invoice.Status;
                return new DashboardInvoiceViewModel
                {
                    Id = invoice.Id,
                    InvoiceNumber = BuildInvoiceNumber(invoice),
                    PatientId = invoice.PatientId,
                    PatientName = PatientName(invoice.PatientId),
                    GrandTotal = invoice.GrandTotal,
                    Status = status,
                    BadgeClass = InvoiceBadgeClass(status),
                    CreatedAt = invoice.CreatedAt
                };
            }

            var lowStockMedicines = medicines
                .Where(m => m.StockQuantity <= m.ReorderLevel)
                .OrderBy(m => m.StockQuantity - m.ReorderLevel)
                .ThenBy(m => m.Name)
                .ToList();
            var unpaidInvoices = invoices
                .Where(i => IsUnpaid(i.Status))
                .ToList();
            var paidInvoices = invoices
                .Where(i => string.Equals(i.Status, "Paid", StringComparison.OrdinalIgnoreCase))
                .ToList();
            var billableInvoices = invoices
                .Where(i => !string.Equals(i.Status, "Cancelled", StringComparison.OrdinalIgnoreCase))
                .ToList();

            var activity = new List<DashboardActivityViewModel>();

            foreach (var patient in patients.OrderByDescending(p => p.CreatedAt).Take(4))
            {
                activity.Add(new DashboardActivityViewModel
                {
                    Title = "New patient registered",
                    Description = patient.FullName,
                    IconClass = "bi bi-person-plus",
                    ToneClass = "tone-blue",
                    Timestamp = patient.CreatedAt,
                    Url = Url.Action("Details", "Patient", new { id = patient.Id }) ?? "/Patient"
                });
            }

            foreach (var appointment in recentAppointments)
            {
                var status = string.IsNullOrWhiteSpace(appointment.Status) ? "Scheduled" : appointment.Status;
                activity.Add(new DashboardActivityViewModel
                {
                    Title = "Appointment scheduled",
                    Description = $"{PatientName(appointment.PatientId)} with {DoctorName(appointment.DoctorId)} · {appointment.AppointmentDate.ToLocalTime():dd MMM yyyy, hh:mm tt}",
                    IconClass = "bi bi-calendar-check",
                    ToneClass = "tone-amber",
                    BadgeText = status,
                    BadgeClass = AppointmentBadgeClass(status),
                    Timestamp = appointment.CreatedAt,
                    Url = Url.Action("Edit", "Appointment", new { id = appointment.Id }) ?? "/Appointment"
                });
            }

            foreach (var record in recentRecords)
            {
                activity.Add(new DashboardActivityViewModel
                {
                    Title = "Consultation recorded",
                    Description = $"{PatientName(record.PatientId)} · {record.Diagnosis}",
                    IconClass = "bi bi-journal-medical",
                    ToneClass = "tone-purple",
                    BadgeText = "Consultation",
                    BadgeClass = "badge-info",
                    Timestamp = record.CreatedAt,
                    Url = Url.Action("Details", "MedicalRecord", new { id = record.Id }) ?? "/MedicalRecord"
                });
            }

            foreach (var invoice in invoices.OrderByDescending(i => i.CreatedAt).Take(5))
            {
                var status = string.IsNullOrWhiteSpace(invoice.Status) ? "Unpaid" : invoice.Status;
                activity.Add(new DashboardActivityViewModel
                {
                    Title = "Invoice created",
                    Description = $"{BuildInvoiceNumber(invoice)} · {PatientName(invoice.PatientId)} · ${invoice.GrandTotal:0.00}",
                    IconClass = "bi bi-receipt",
                    ToneClass = "tone-green",
                    BadgeText = status,
                    BadgeClass = InvoiceBadgeClass(status),
                    Timestamp = invoice.CreatedAt,
                    Url = Url.Action("Details", "Invoice", new { id = invoice.Id }) ?? "/Invoice"
                });
            }

            var todayAppointmentItems = todayAppointments
                .OrderBy(a => a.AppointmentDate)
                .Select(BuildAppointmentItem)
                .ToList();
            var upcomingAppointmentItems = upcomingAppointments
                .Where(a => IsScheduled(a.Status))
                .OrderBy(a => a.AppointmentDate)
                .Select(BuildAppointmentItem)
                .ToList();
            var consultationQueueItems = todayAppointmentItems
                .Where(a => IsScheduled(a.Status))
                .ToList();

            var lowStockMedicineItems = lowStockMedicines
                .Select(m => new DashboardLowStockMedicineViewModel
                {
                    Id = m.Id,
                    Name = m.Name,
                    StockQuantity = m.StockQuantity,
                    ReorderLevel = m.ReorderLevel
                })
                .ToList();

            var recentRecordItems = recentRecords
                .Select(record => new DashboardMedicalRecordViewModel
                {
                    Id = record.Id,
                    PatientId = record.PatientId,
                    PatientName = PatientName(record.PatientId),
                    DoctorName = DoctorName(record.DoctorId),
                    Diagnosis = record.Diagnosis,
                    PrescriptionCount = record.Prescriptions?.Count ?? 0,
                    CreatedAt = record.CreatedAt
                })
                .ToList();

            var recentInvoiceItems = invoices
                .OrderByDescending(i => i.CreatedAt)
                .Take(6)
                .Select(BuildInvoiceItem)
                .ToList();
            var pendingInvoiceItems = unpaidInvoices
                .OrderByDescending(i => i.CreatedAt)
                .Take(6)
                .Select(BuildInvoiceItem)
                .ToList();

            var recentPatientItems = patients
                .OrderByDescending(p => p.CreatedAt)
                .Take(5)
                .Select(p => new DashboardPatientViewModel
                {
                    Id = p.Id,
                    FullName = p.FullName,
                    Phone = p.Phone,
                    BloodType = string.IsNullOrWhiteSpace(p.BloodType) ? "Unknown" : p.BloodType,
                    CreatedAt = p.CreatedAt
                })
                .ToList();

            var staffMembers = users
                .OrderByDescending(u => u.CreatedAt)
                .Take(4)
                .Select(u => new DashboardStaffViewModel
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Username = u.Username,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    RoleBadgeClass = StaffRoleBadgeClass(u.Role)
                })
                .ToList();

            var model = new DashboardViewModel
            {
                Role = role,
                StaffName = User.Identity?.Name ?? "there",
                TotalPatients = patients.Count,
                TotalDoctors = doctors.Count,
                TodayAppointments = todayAppointments.Count,
                TodayScheduledAppointments = consultationQueueItems.Count,
                TodayCompletedAppointments = todayAppointments.Count(a =>
                    string.Equals(a.Status, "Completed", StringComparison.OrdinalIgnoreCase)),
                UpcomingAppointments = upcomingAppointmentItems.Count,
                TotalMedicalRecords = totalMedicalRecords,
                TodayConsultations = todayConsultations,
                LowStockMedicines = lowStockMedicines.Count,
                TotalInvoices = billableInvoices.Count,
                TotalInvoicesAmount = billableInvoices.Sum(i => i.GrandTotal),
                UnpaidInvoices = unpaidInvoices.Count,
                UnpaidInvoicesTotal = unpaidInvoices.Sum(i => i.GrandTotal),
                PaidInvoices = paidInvoices.Count,
                PaidInvoicesTotal = paidInvoices.Sum(i => i.GrandTotal),
                ConsultationRevenue = billableInvoices.Sum(i => i.ConsultationFee),
                MedicineRevenue = billableInvoices.Sum(i => i.MedicineTotal),
                DiscountsTotal = billableInvoices.Sum(i => i.Discount),
                NetRevenue = billableInvoices.Sum(i => i.GrandTotal),
                TotalStaff = users.Count,
                ActiveStaff = users.Count(u => u.IsActive),
                AdminStaffCount = users.Count(u => string.Equals(u.Role, "Admin", StringComparison.OrdinalIgnoreCase)),
                DoctorStaffCount = users.Count(u => string.Equals(u.Role, "Doctor", StringComparison.OrdinalIgnoreCase)),
                ReceptionistStaffCount = users.Count(u => string.Equals(u.Role, "Receptionist", StringComparison.OrdinalIgnoreCase)),
                CashierStaffCount = users.Count(u => string.Equals(u.Role, "Cashier", StringComparison.OrdinalIgnoreCase)),
                Today = localToday,
                RecentActivity = activity
                    .OrderByDescending(a => a.Timestamp)
                    .Take(5)
                    .ToList(),
                TodayAppointmentItems = todayAppointmentItems,
                UpcomingAppointmentItems = upcomingAppointmentItems,
                ConsultationQueueItems = consultationQueueItems,
                LowStockMedicineItems = lowStockMedicineItems,
                RecentRecordItems = recentRecordItems,
                RecentInvoiceItems = recentInvoiceItems,
                PendingInvoiceItems = pendingInvoiceItems,
                RecentPatientItems = recentPatientItems,
                StaffMembers = staffMembers
            };

            return View(model);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private static bool IsUnpaid(string? status)
        {
            return string.IsNullOrWhiteSpace(status) || string.Equals(status, "Unpaid", StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsScheduled(string? status)
        {
            return string.IsNullOrWhiteSpace(status) || string.Equals(status, "Scheduled", StringComparison.OrdinalIgnoreCase);
        }

        private static string AppointmentBadgeClass(string status) => status switch
        {
            "Completed" => "badge-completed",
            "Cancelled" => "badge-cancelled",
            _ => "badge-scheduled"
        };

        private static string InvoiceBadgeClass(string status) => status switch
        {
            "Paid" => "badge-paid",
            "Cancelled" => "badge-cancelled",
            _ => "badge-unpaid"
        };

        private static string StaffRoleBadgeClass(string? role) => role?.ToLowerInvariant() switch
        {
            "admin" => "dashboard-role-badge role-admin",
            "doctor" => "dashboard-role-badge role-doctor",
            "cashier" => "dashboard-role-badge role-cashier",
            _ => "dashboard-role-badge role-receptionist"
        };

        private static string NormalizeRole(string? role) => role?.Trim().ToLowerInvariant() switch
        {
            "admin" => "Admin",
            "doctor" => "Doctor",
            "cashier" => "Cashier",
            _ => "Receptionist"
        };

        private static string BuildInvoiceNumber(Invoice invoice)
        {
            var suffix = invoice.Id.Length >= 6
                ? invoice.Id[..6].ToUpperInvariant()
                : invoice.Id.ToUpperInvariant();

            return $"INV-{invoice.CreatedAt:yyyyMMdd}-{suffix}";
        }
    }
}
