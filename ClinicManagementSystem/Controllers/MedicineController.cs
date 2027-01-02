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
    [Authorize(Roles = "Admin,Doctor")]
    public class MedicineController : Controller
    {
        private readonly MongoDbService _db;

        public MedicineController(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<Medicine> Medicines => _db.GetCollection<Medicine>("medicines");
        private IMongoCollection<MedicineCategory> Categories => _db.GetCollection<MedicineCategory>("medicine_categories");
        private IMongoCollection<MedicalRecord> MedicalRecords => _db.GetCollection<MedicalRecord>("medical_records");

        public async Task<IActionResult> Index(string? categoryId, int? page, int? pageSize)
        {
            var selectedCategory = categoryId?.Trim();
            var hasFilter = !string.IsNullOrWhiteSpace(selectedCategory);
            var filter = hasFilter
                ? Builders<Medicine>.Filter.Eq(m => m.CategoryId, selectedCategory)
                : Builders<Medicine>.Filter.Empty;
            var sort = Builders<Medicine>.Sort
                .Ascending(m => m.Name)
                .Ascending(m => m.Id);
            var pagedMedicines = await PaginationService.GetPagedAsync(Medicines, filter, sort, page, pageSize);

            var categories = await Categories
                .Find(_ => true)
                .SortBy(c => c.Name)
                .ToListAsync();
            var categoriesById = categories.ToDictionary(c => c.Id);

            var rows = pagedMedicines.Items.Select(m =>
            {
                categoriesById.TryGetValue(m.CategoryId, out var category);
                return new MedicineListItemViewModel
                {
                    Id = m.Id,
                    CategoryId = m.CategoryId,
                    CategoryName = category?.Name ?? "Uncategorized",
                    CategoryIsActive = category?.IsActive ?? false,
                    Name = m.Name,
                    UnitPrice = m.UnitPrice,
                    StockQuantity = m.StockQuantity,
                    ReorderLevel = m.ReorderLevel,
                    ExpiryDate = m.ExpiryDate
                };
            }).ToList();

            var filterOptions = new List<SelectListItem>
            {
                new("All categories", string.Empty) { Selected = !hasFilter }
            };
            filterOptions.AddRange(categories.Select(c => new SelectListItem(
                c.IsActive ? c.Name : $"{c.Name} (Inactive)",
                c.Id)
            {
                Selected = string.Equals(c.Id, selectedCategory, StringComparison.Ordinal)
            }));

            ViewBag.CategoryOptions = filterOptions;
            ViewData["SelectedCategory"] = selectedCategory ?? string.Empty;
            ViewData["SelectedCategoryName"] = categoriesById.TryGetValue(selectedCategory ?? string.Empty, out var selected)
                ? selected.Name
                : string.Empty;

            return View(pagedMedicines.Map(rows));
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await PopulateCategoriesAsync();
            return View(new MedicineViewModel { ReorderLevel = 10, StockQuantity = 0 });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicineViewModel model)
        {
            if (!ModelState.IsValid || !await ValidateCategoryAsync(model))
            {
                await PopulateCategoriesAsync();
                return View(model);
            }

            var medicine = new Medicine
            {
                Id = ObjectId.GenerateNewId().ToString(),
                CategoryId = model.CategoryId,
                Name = model.Name.Trim(),
                UnitPrice = decimal.Round(model.UnitPrice, 2, MidpointRounding.AwayFromZero),
                StockQuantity = model.StockQuantity,
                ReorderLevel = model.ReorderLevel,
                ExpiryDate = model.ExpiryDate?.Date
            };

            await Medicines.InsertOneAsync(medicine);
            TempData["Success"] = $"Medicine \"{medicine.Name}\" was added successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var medicine = await FindMedicineAsync(id);
            if (medicine == null)
            {
                TempData["Error"] = "Medicine not found.";
                return RedirectToAction(nameof(Index));
            }

            await PopulateCategoriesAsync();
            var model = new MedicineViewModel
            {
                Id = medicine.Id,
                CategoryId = medicine.CategoryId,
                Name = medicine.Name,
                UnitPrice = medicine.UnitPrice,
                StockQuantity = medicine.StockQuantity,
                ReorderLevel = medicine.ReorderLevel,
                ExpiryDate = medicine.ExpiryDate?.Date
            };

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, MedicineViewModel model)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                TempData["Error"] = "Medicine not found.";
                return RedirectToAction(nameof(Index));
            }

            if (!ModelState.IsValid || !await ValidateCategoryAsync(model))
            {
                model.Id = id;
                await PopulateCategoriesAsync();
                return View(model);
            }

            var existing = await FindMedicineAsync(id);
            if (existing == null)
            {
                TempData["Error"] = "Medicine not found.";
                return RedirectToAction(nameof(Index));
            }

            existing.CategoryId = model.CategoryId;
            existing.Name = model.Name.Trim();
            existing.UnitPrice = decimal.Round(model.UnitPrice, 2, MidpointRounding.AwayFromZero);
            existing.StockQuantity = model.StockQuantity;
            existing.ReorderLevel = model.ReorderLevel;
            existing.ExpiryDate = model.ExpiryDate?.Date;

            await Medicines.ReplaceOneAsync(m => m.Id == id, existing);
            TempData["Success"] = $"Medicine \"{existing.Name}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var medicine = await FindMedicineAsync(id);
            if (medicine == null)
            {
                TempData["Error"] = "Medicine not found.";
                return RedirectToAction(nameof(Index));
            }

            var isPrescribed = await MedicalRecords
                .Find(Builders<MedicalRecord>.Filter.ElemMatch(r => r.Prescriptions, p => p.MedicineId == id))
                .AnyAsync();

            if (isPrescribed)
            {
                TempData["Error"] = $"Cannot delete medicine \"{medicine.Name}\" because it is included in medical records or prescriptions.";
                return RedirectToAction(nameof(Index));
            }

            await Medicines.DeleteOneAsync(m => m.Id == id);
            TempData["Success"] = $"Medicine \"{medicine.Name}\" was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restock(string id, int quantity)
        {
            var medicine = await FindMedicineAsync(id);
            if (medicine == null)
            {
                TempData["Error"] = "Medicine not found.";
                return RedirectToAction(nameof(Index));
            }

            if (quantity <= 0)
            {
                TempData["Error"] = "Restock quantity must be greater than zero.";
                return RedirectToAction(nameof(Index));
            }

            medicine.StockQuantity += quantity;
            await Medicines.ReplaceOneAsync(m => m.Id == id, medicine);

            TempData["Success"] = $"Added {quantity} units to \"{medicine.Name}\". New stock: {medicine.StockQuantity}.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> ValidateCategoryAsync(MedicineViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.CategoryId) ||
                !ObjectId.TryParse(model.CategoryId, out _) ||
                !await Categories.Find(c => c.Id == model.CategoryId).AnyAsync())
            {
                ModelState.AddModelError(nameof(model.CategoryId), "Selected category was not found.");
                return false;
            }

            return true;
        }

        private async Task PopulateCategoriesAsync()
        {
            var categories = await Categories
                .Find(_ => true)
                .SortBy(c => c.Name)
                .ToListAsync();

            var options = new List<SelectListItem>
            {
                new("Select category", string.Empty)
            };
            options.AddRange(categories.Select(c => new SelectListItem(
                c.IsActive ? c.Name : $"{c.Name} (Inactive)",
                c.Id)));

            ViewBag.Categories = options;
            ViewBag.CategoryCount = categories.Count;
        }

        private async Task<Medicine?> FindMedicineAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            return await Medicines.Find(m => m.Id == id).FirstOrDefaultAsync();
        }
    }
}
