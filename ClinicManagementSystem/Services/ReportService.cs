using System.Globalization;
using System.Text;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Models.ViewModels;
using MongoDB.Driver;

namespace ClinicManagementSystem.Services
{
    public class ReportService
    {
        private readonly MongoDbService _db;

        public ReportService(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<Appointment> Appointments => _db.GetCollection<Appointment>("appointments");
        private IMongoCollection<MedicalRecord> MedicalRecords => _db.GetCollection<MedicalRecord>("medical_records");
        private IMongoCollection<Medicine> Medicines => _db.GetCollection<Medicine>("medicines");
        private IMongoCollection<Invoice> Invoices => _db.GetCollection<Invoice>("invoices");

        public async Task<ReportViewModel> BuildAsync(string? period, int? year, int? month)
        {
            var now = DateTime.Now;
            var normalizedPeriod = string.Equals(period, "yearly", StringComparison.OrdinalIgnoreCase) ? "yearly" : "monthly";
            var selectedYear = year is >= 2000 and <= 2100 ? year.Value : now.Year;
            var selectedMonth = month is >= 1 and <= 12 ? month.Value : now.Month;

            DateTime localStart;
            DateTime localEnd;
            if (normalizedPeriod == "yearly")
            {
                localStart = new DateTime(selectedYear, 1, 1);
                localEnd = localStart.AddYears(1);
            }
            else
            {
                localStart = new DateTime(selectedYear, selectedMonth, 1);
                localEnd = localStart.AddMonths(1);
            }

            var startUtc = TimeZoneInfo.ConvertTimeToUtc(localStart, TimeZoneInfo.Local);
            var endUtc = TimeZoneInfo.ConvertTimeToUtc(localEnd, TimeZoneInfo.Local);

            var appointmentFilter = Builders<Appointment>.Filter.Gte(a => a.AppointmentDate, startUtc) &
                                    Builders<Appointment>.Filter.Lt(a => a.AppointmentDate, endUtc);
            var recordFilter = Builders<MedicalRecord>.Filter.Gte(r => r.CreatedAt, startUtc) &
                               Builders<MedicalRecord>.Filter.Lt(r => r.CreatedAt, endUtc);
            var invoiceFilter = Builders<Invoice>.Filter.Gte(i => i.CreatedAt, startUtc) &
                                Builders<Invoice>.Filter.Lt(i => i.CreatedAt, endUtc);

            var appointments = await Appointments.Find(appointmentFilter).ToListAsync();
            var records = await MedicalRecords.Find(recordFilter).ToListAsync();
            var invoices = await Invoices.Find(invoiceFilter).ToListAsync();
            var medicines = await Medicines.Find(_ => true).ToListAsync();

            var scheduledAppointments = appointments.Count(a => NormalizeAppointmentStatus(a.Status) == "Scheduled");
            var completedAppointments = appointments.Count(a => NormalizeAppointmentStatus(a.Status) == "Completed");
            var cancelledAppointments = appointments.Count(a => NormalizeAppointmentStatus(a.Status) == "Cancelled");

            var paidInvoices = invoices.Where(i => NormalizeInvoiceStatus(i.Status) == "Paid").ToList();
            var unpaidInvoices = invoices.Where(i => NormalizeInvoiceStatus(i.Status) == "Unpaid").ToList();
            var cancelledInvoices = invoices.Where(i => NormalizeInvoiceStatus(i.Status) == "Cancelled").ToList();
            var billableInvoices = invoices.Where(i => NormalizeInvoiceStatus(i.Status) != "Cancelled").ToList();

            var prescriptions = records
                .SelectMany(record => (record.Prescriptions ?? new List<PrescriptionItem>())
                    .Select(item => new { Record = record, Item = item }))
                .ToList();

            var prescribedMedicines = prescriptions
                .GroupBy(entry =>
                {
                    var id = entry.Item.MedicineId?.Trim();
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        return id;
                    }

                    var name = entry.Item.MedicineName?.Trim().ToLowerInvariant();
                    return string.IsNullOrWhiteSpace(name) ? "unknown" : $"name:{name}";
                })
                .Select(group => new ReportPrescribedMedicineViewModel
                {
                    MedicineId = group.First().Item.MedicineId,
                    MedicineName = group
                        .Select(entry => entry.Item.MedicineName)
                        .FirstOrDefault(name => !string.IsNullOrWhiteSpace(name)) ?? "Unknown medicine",
                    PrescriptionCount = group.Count(),
                    Quantity = group.Sum(entry => entry.Item.Quantity),
                    Subtotal = group.Sum(entry => entry.Item.Subtotal)
                })
                .OrderByDescending(item => item.Quantity)
                .ThenBy(item => item.MedicineName)
                .ToList();

            var lowStockMedicines = medicines
                .Where(m => m.StockQuantity <= m.ReorderLevel)
                .OrderBy(m => m.StockQuantity - m.ReorderLevel)
                .ThenBy(m => m.Name)
                .Select(m => new ReportLowStockMedicineViewModel
                {
                    Id = m.Id,
                    Name = m.Name,
                    StockQuantity = m.StockQuantity,
                    ReorderLevel = m.ReorderLevel,
                    UnitPrice = m.UnitPrice,
                    ExpiryDate = m.ExpiryDate
                })
                .ToList();

            var availableYears = Enumerable.Range(now.Year - 5, 8)
                .Append(selectedYear)
                .Distinct()
                .OrderByDescending(y => y)
                .ToList();

            var breakdownRows = normalizedPeriod == "yearly"
                ? BuildYearlyBreakdown(selectedYear, appointments, records, invoices, billableInvoices)
                : BuildMonthlyBreakdown(appointments, records, invoices, billableInvoices);

            var periodLabel = normalizedPeriod == "yearly"
                ? $"Year {selectedYear}"
                : new DateTime(selectedYear, selectedMonth, 1).ToString("MMMM yyyy", CultureInfo.InvariantCulture);

            return new ReportViewModel
            {
                Period = normalizedPeriod,
                Year = selectedYear,
                Month = selectedMonth,
                RangeStartLocal = localStart,
                RangeEndLocal = localEnd,
                PeriodLabel = periodLabel,
                BreakdownTitle = normalizedPeriod == "yearly" ? "Monthly Breakdown" : "Daily Breakdown",
                BreakdownNote = normalizedPeriod == "yearly"
                    ? "Appointments, consultations, invoices, and net revenue by month."
                    : "Days with recorded clinic activity in the selected month.",
                GeneratedAt = now,
                AvailableYears = availableYears,
                TotalAppointments = appointments.Count,
                ScheduledAppointments = scheduledAppointments,
                CompletedAppointments = completedAppointments,
                CancelledAppointments = cancelledAppointments,
                TotalConsultations = records.Count,
                TotalPrescriptions = prescriptions.Count,
                TotalPrescribedQuantity = prescriptions.Sum(entry => entry.Item.Quantity),
                TotalInvoices = invoices.Count,
                PaidInvoices = paidInvoices.Count,
                UnpaidInvoices = unpaidInvoices.Count,
                CancelledInvoices = cancelledInvoices.Count,
                ConsultationFees = billableInvoices.Sum(i => i.ConsultationFee),
                MedicineRevenue = billableInvoices.Sum(i => i.MedicineTotal),
                Discounts = billableInvoices.Sum(i => i.Discount),
                NetRevenue = billableInvoices.Sum(i => i.GrandTotal),
                CollectedRevenue = paidInvoices.Sum(i => i.GrandTotal),
                OutstandingRevenue = unpaidInvoices.Sum(i => i.GrandTotal),
                TotalMedicines = medicines.Count,
                LowStockMedicines = lowStockMedicines.Count,
                BreakdownRows = breakdownRows,
                PrescribedMedicines = prescribedMedicines,
                LowStockMedicineItems = lowStockMedicines
            };
        }

        public string BuildCsv(ReportViewModel report)
        {
            var builder = new StringBuilder();
            builder.AppendLine("Clinic Management System - Clinic Report");
            builder.AppendLine($"Period,{CsvValue(report.Period == "yearly" ? "Yearly" : "Monthly")}");
            builder.AppendLine($"Report Period,{CsvValue(report.PeriodLabel)}");
            builder.AppendLine($"Date Range,{CsvValue($"{report.RangeStartLocal:dd MMM yyyy} - {report.RangeEndLocal.AddDays(-1):dd MMM yyyy}")}");
            builder.AppendLine($"Generated At,{CsvValue(report.GeneratedAt.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture))}");
            builder.AppendLine();

            builder.AppendLine("Summary");
            builder.AppendLine("Metric,Value");
            builder.AppendLine($"Total Appointments,{report.TotalAppointments}");
            builder.AppendLine($"Scheduled Appointments,{report.ScheduledAppointments}");
            builder.AppendLine($"Completed Appointments,{report.CompletedAppointments}");
            builder.AppendLine($"Cancelled Appointments,{report.CancelledAppointments}");
            builder.AppendLine($"Total Consultations,{report.TotalConsultations}");
            builder.AppendLine($"Prescription Items,{report.TotalPrescriptions}");
            builder.AppendLine($"Units Prescribed,{report.TotalPrescribedQuantity}");
            builder.AppendLine($"Total Invoices,{report.TotalInvoices}");
            builder.AppendLine($"Paid Invoices,{report.PaidInvoices}");
            builder.AppendLine($"Unpaid Invoices,{report.UnpaidInvoices}");
            builder.AppendLine($"Cancelled Invoices,{report.CancelledInvoices}");
            builder.AppendLine();
            builder.AppendLine("Revenue Breakdown");
            builder.AppendLine("Metric,Amount");
            builder.AppendLine($"Consultation Fees,{report.ConsultationFees.ToString("0.00", CultureInfo.InvariantCulture)}");
            builder.AppendLine($"Medicine Revenue,{report.MedicineRevenue.ToString("0.00", CultureInfo.InvariantCulture)}");
            builder.AppendLine($"Discounts,{report.Discounts.ToString("0.00", CultureInfo.InvariantCulture)}");
            builder.AppendLine($"Net Revenue,{report.NetRevenue.ToString("0.00", CultureInfo.InvariantCulture)}");
            builder.AppendLine($"Collected,{report.CollectedRevenue.ToString("0.00", CultureInfo.InvariantCulture)}");
            builder.AppendLine($"Outstanding,{report.OutstandingRevenue.ToString("0.00", CultureInfo.InvariantCulture)}");
            builder.AppendLine();

            builder.AppendLine(report.BreakdownTitle);
            builder.AppendLine("Period,Appointments,Consultations,Invoices,Net Revenue");
            foreach (var row in report.BreakdownRows)
            {
                builder.AppendLine($"{CsvValue(row.Label)},{row.Appointments},{row.Consultations},{row.Invoices},{row.NetRevenue.ToString("0.00", CultureInfo.InvariantCulture)}");
            }
            builder.AppendLine();

            builder.AppendLine("Prescribed Medicines");
            builder.AppendLine("Medicine,Prescriptions,Quantity Prescribed,Subtotal");
            foreach (var item in report.PrescribedMedicines)
            {
                builder.AppendLine($"{CsvValue(item.MedicineName)},{item.PrescriptionCount},{item.Quantity},{item.Subtotal.ToString("0.00", CultureInfo.InvariantCulture)}");
            }
            builder.AppendLine();

            builder.AppendLine("Low-Stock Medicines (Current Snapshot)");
            builder.AppendLine("Medicine,Stock Quantity,Reorder Level,Unit Price");
            foreach (var item in report.LowStockMedicineItems)
            {
                builder.AppendLine($"{CsvValue(item.Name)},{item.StockQuantity},{item.ReorderLevel},{item.UnitPrice.ToString("0.00", CultureInfo.InvariantCulture)}");
            }

            return builder.ToString();
        }

        private static List<ReportBreakdownRowViewModel> BuildYearlyBreakdown(
            int year,
            List<Appointment> appointments,
            List<MedicalRecord> records,
            List<Invoice> invoices,
            List<Invoice> billableInvoices)
        {
            var appointmentsByMonth = appointments
                .GroupBy(a => a.AppointmentDate.ToLocalTime().Month)
                .ToDictionary(g => g.Key, g => g.Count());
            var recordsByMonth = records
                .GroupBy(r => r.CreatedAt.ToLocalTime().Month)
                .ToDictionary(g => g.Key, g => g.Count());
            var invoicesByMonth = invoices
                .GroupBy(i => i.CreatedAt.ToLocalTime().Month)
                .ToDictionary(g => g.Key, g => g.Count());
            var revenueByMonth = billableInvoices
                .GroupBy(i => i.CreatedAt.ToLocalTime().Month)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.GrandTotal));

            return Enumerable.Range(1, 12)
                .Select(month => new ReportBreakdownRowViewModel
                {
                    Label = new DateTime(year, month, 1).ToString("MMM", CultureInfo.InvariantCulture),
                    Sublabel = $"{month:00}/{year}",
                    Appointments = appointmentsByMonth.GetValueOrDefault(month),
                    Consultations = recordsByMonth.GetValueOrDefault(month),
                    Invoices = invoicesByMonth.GetValueOrDefault(month),
                    NetRevenue = revenueByMonth.GetValueOrDefault(month)
                })
                .ToList();
        }

        private static List<ReportBreakdownRowViewModel> BuildMonthlyBreakdown(
            List<Appointment> appointments,
            List<MedicalRecord> records,
            List<Invoice> invoices,
            List<Invoice> billableInvoices)
        {
            var appointmentsByDate = appointments
                .GroupBy(a => a.AppointmentDate.ToLocalTime().Date)
                .ToDictionary(g => g.Key, g => g.Count());
            var recordsByDate = records
                .GroupBy(r => r.CreatedAt.ToLocalTime().Date)
                .ToDictionary(g => g.Key, g => g.Count());
            var invoicesByDate = invoices
                .GroupBy(i => i.CreatedAt.ToLocalTime().Date)
                .ToDictionary(g => g.Key, g => g.Count());
            var revenueByDate = billableInvoices
                .GroupBy(i => i.CreatedAt.ToLocalTime().Date)
                .ToDictionary(g => g.Key, g => g.Sum(i => i.GrandTotal));

            var dates = appointmentsByDate.Keys
                .Concat(recordsByDate.Keys)
                .Concat(invoicesByDate.Keys)
                .Distinct()
                .OrderBy(date => date);

            return dates
                .Select(date => new ReportBreakdownRowViewModel
                {
                    Label = date.ToString("dd MMM", CultureInfo.InvariantCulture),
                    Sublabel = date.ToString("dddd", CultureInfo.InvariantCulture),
                    Appointments = appointmentsByDate.GetValueOrDefault(date),
                    Consultations = recordsByDate.GetValueOrDefault(date),
                    Invoices = invoicesByDate.GetValueOrDefault(date),
                    NetRevenue = revenueByDate.GetValueOrDefault(date)
                })
                .ToList();
        }

        private static string NormalizeAppointmentStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
            {
                return "Scheduled";
            }

            var trimmed = status.Trim();
            if (string.Equals(trimmed, "Completed", StringComparison.OrdinalIgnoreCase))
            {
                return "Completed";
            }

            if (string.Equals(trimmed, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return "Cancelled";
            }

            return "Scheduled";
        }

        private static string NormalizeInvoiceStatus(string? status)
        {
            if (string.IsNullOrWhiteSpace(status))
            {
                return "Unpaid";
            }

            var trimmed = status.Trim();
            if (string.Equals(trimmed, "Paid", StringComparison.OrdinalIgnoreCase))
            {
                return "Paid";
            }

            if (string.Equals(trimmed, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return "Cancelled";
            }

            return "Unpaid";
        }

        private static string CsvValue(string? value)
        {
            var text = value ?? string.Empty;
            if (text.Contains(',') || text.Contains('"') || text.Contains('\n') || text.Contains('\r'))
            {
                return $"\"{text.Replace("\"", "\"\"")}\"";
            }

            return text;
        }
    }
}
