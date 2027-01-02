using ClinicManagementSystem.Models;
using ClinicManagementSystem.Models.ViewModels;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin,Doctor")]
    public class MedicineCategoryController : Controller
    {
        private readonly MongoDbService _db;

        public MedicineCategoryController(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<MedicineCategory> Categories => _db.GetCollection<MedicineCategory>("medicine_categories");
        private IMongoCollection<Medicine> Medicines => _db.GetCollection<Medicine>("medicines");

        public async Task<IActionResult> Index()
        {
            var categories = await Categories
                .Find(_ => true)
                .SortBy(c => c.Name)
                .ToListAsync();

            return View(categories);
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public IActionResult Create()
        {
            return View(new MedicineCategoryViewModel { IsActive = true });
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(MedicineCategoryViewModel model)
        {
            if (await IsNameTakenAsync(model.Name, null))
            {
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var category = new MedicineCategory
            {
                Id = ObjectId.GenerateNewId().ToString(),
                Name = model.Name.Trim(),
                Description = model.Description?.Trim() ?? string.Empty,
                IsActive = model.IsActive
            };

            await Categories.InsertOneAsync(category);
            TempData["Success"] = $"Category \"{category.Name}\" was added successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var category = await FindCategoryAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Medicine category not found.";
                return RedirectToAction(nameof(Index));
            }

            var model = new MedicineCategoryViewModel
            {
                Id = category.Id,
                Name = category.Name,
                Description = category.Description,
                IsActive = category.IsActive
            };

            return View(model);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, MedicineCategoryViewModel model)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                TempData["Error"] = "Medicine category not found.";
                return RedirectToAction(nameof(Index));
            }

            if (await IsNameTakenAsync(model.Name, id))
            {
                ModelState.AddModelError(nameof(model.Name), "A category with this name already exists.");
            }

            if (!ModelState.IsValid)
            {
                model.Id = id;
                return View(model);
            }

            var existing = await Categories.Find(c => c.Id == id).FirstOrDefaultAsync();
            if (existing == null)
            {
                TempData["Error"] = "Medicine category not found.";
                return RedirectToAction(nameof(Index));
            }

            existing.Name = model.Name.Trim();
            existing.Description = model.Description?.Trim() ?? string.Empty;
            existing.IsActive = model.IsActive;

            await Categories.ReplaceOneAsync(c => c.Id == id, existing);
            TempData["Success"] = $"Category \"{existing.Name}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var category = await FindCategoryAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Medicine category not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(category);
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var category = await FindCategoryAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Medicine category not found.";
                return RedirectToAction(nameof(Index));
            }

            var hasMedicines = await Medicines
                .Find(m => m.CategoryId == id)
                .AnyAsync();

            if (hasMedicines)
            {
                TempData["Error"] = $"Cannot delete category \"{category.Name}\" because it has linked medicines. Mark the category as inactive instead.";
                return RedirectToAction(nameof(Index));
            }

            await Categories.DeleteOneAsync(c => c.Id == id);
            TempData["Success"] = $"Category \"{category.Name}\" was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        [Authorize(Roles = "Admin")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(string id)
        {
            var category = await FindCategoryAsync(id);
            if (category == null)
            {
                TempData["Error"] = "Medicine category not found.";
                return RedirectToAction(nameof(Index));
            }

            category.IsActive = !category.IsActive;
            await Categories.ReplaceOneAsync(c => c.Id == id, category);

            TempData["Success"] = category.IsActive
                ? $"Category \"{category.Name}\" is now active."
                : $"Category \"{category.Name}\" is now inactive.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<bool> IsNameTakenAsync(string? name, string? excludeId)
        {
            var trimmed = name?.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return false;
            }

            var categories = await Categories
                .Find(_ => true)
                .ToListAsync();

            return categories.Any(c =>
                !string.Equals(c.Id, excludeId, StringComparison.Ordinal) &&
                string.Equals(c.Name.Trim(), trimmed, StringComparison.OrdinalIgnoreCase));
        }

        private async Task<MedicineCategory?> FindCategoryAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            return await Categories.Find(c => c.Id == id).FirstOrDefaultAsync();
        }
    }
}
