using System.Text;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportController : Controller
    {
        private readonly ReportService _reports;

        public ReportController(ReportService reports)
        {
            _reports = reports;
        }

        [HttpGet]
        public async Task<IActionResult> Index(string? period, int? year, int? month)
        {
            var model = await _reports.BuildAsync(period, year, month);
            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> ExportCsv(string? period, int? year, int? month)
        {
            var model = await _reports.BuildAsync(period, year, month);
            var csv = _reports.BuildCsv(model);
            var preamble = Encoding.UTF8.GetPreamble();
            var content = Encoding.UTF8.GetBytes(csv);
            var bytes = preamble.Concat(content).ToArray();
            var suffix = model.Period == "yearly"
                ? $"{model.Year}"
                : $"{model.Year}-{model.Month:00}";
            var fileName = $"clinic-report-{model.Period}-{suffix}.csv";

            return File(bytes, "text/csv; charset=utf-8", fileName);
        }
    }
}
