using System.Security.Claims;
using ClinicManagementSystem.Models.ViewModels;
using ClinicManagementSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicManagementSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UserController : Controller
    {
        private readonly UserService _users;

        public UserController(UserService users)
        {
            _users = users;
        }

        private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<IActionResult> Index()
        {
            var users = await _users.GetAllAsync();
            ViewData["CurrentUserId"] = CurrentUserId;
            return View(users);
        }

        [HttpGet]
        public async Task<IActionResult> Details(string id)
        {
            var user = await _users.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            ViewData["CurrentUserId"] = CurrentUserId;
            return View(user);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new UserViewModel { Role = "Receptionist", IsActive = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(UserViewModel model)
        {
            await ValidateUserAsync(model, null, isCreate: true);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Role = NormalizeRole(model.Role);
            var user = await _users.CreateAsync(model);
            TempData["Success"] = $"User \"{user.FullName}\" was created successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(string id)
        {
            var user = await _users.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            return View(new UserViewModel
            {
                Id = user.Id,
                FullName = user.FullName,
                Username = user.Username,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(string id, UserViewModel model)
        {
            var existing = await _users.FindByIdAsync(id);
            if (existing == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            model.Id = id;
            var isSelf = string.Equals(CurrentUserId, id, StringComparison.Ordinal);
            if (isSelf)
            {
                if (!string.Equals(model.Role, "Admin", StringComparison.OrdinalIgnoreCase))
                {
                    ModelState.AddModelError(nameof(model.Role), "You cannot change your own administrator role.");
                }

                if (!model.IsActive)
                {
                    ModelState.AddModelError(nameof(model.IsActive), "You cannot deactivate your own account.");
                }
            }

            if (existing.IsActive &&
                string.Equals(existing.Role, "Admin", StringComparison.OrdinalIgnoreCase) &&
                (!model.IsActive || !string.Equals(model.Role, "Admin", StringComparison.OrdinalIgnoreCase)))
            {
                var remainingAdmins = await _users.CountActiveAdminsAsync(id);
                if (remainingAdmins == 0)
                {
                    ModelState.AddModelError(string.Empty, "At least one active administrator account must remain.");
                }
            }

            await ValidateUserAsync(model, id, isCreate: false);
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.Role = NormalizeRole(model.Role);
            var updated = await _users.UpdateAsync(id, model);
            if (!updated)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"User \"{model.FullName.Trim()}\" was updated successfully.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(string id)
        {
            var user = await _users.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            if (string.Equals(CurrentUserId, id, StringComparison.Ordinal))
            {
                TempData["Error"] = "You cannot deactivate your own account.";
                return RedirectToAction(nameof(Index));
            }

            if (user.IsActive && string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                var remainingAdmins = await _users.CountActiveAdminsAsync(id);
                if (remainingAdmins == 0)
                {
                    TempData["Error"] = "At least one active administrator account must remain.";
                    return RedirectToAction(nameof(Index));
                }
            }

            await _users.SetActiveAsync(id, !user.IsActive);
            TempData["Success"] = user.IsActive
                ? $"User \"{user.FullName}\" has been deactivated."
                : $"User \"{user.FullName}\" is now active.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(string id)
        {
            var user = await _users.FindByIdAsync(id);
            if (user == null)
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            if (string.Equals(CurrentUserId, id, StringComparison.Ordinal))
            {
                TempData["Error"] = "You cannot delete your own account.";
                return RedirectToAction(nameof(Index));
            }

            if (user.IsActive && string.Equals(user.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                var remainingAdmins = await _users.CountActiveAdminsAsync(id);
                if (remainingAdmins == 0)
                {
                    TempData["Error"] = "At least one active administrator account must remain.";
                    return RedirectToAction(nameof(Index));
                }
            }

            if (!await _users.DeleteAsync(id))
            {
                TempData["Error"] = "User not found.";
                return RedirectToAction(nameof(Index));
            }

            TempData["Success"] = $"User \"{user.FullName}\" was deleted successfully.";
            return RedirectToAction(nameof(Index));
        }

        private async Task ValidateUserAsync(UserViewModel model, string? excludeId, bool isCreate)
        {
            if (!UserViewModel.Roles.Any(r => string.Equals(r, model.Role, StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(nameof(model.Role), "Please select a valid role.");
            }

            if (await _users.IsUsernameTakenAsync(model.Username, excludeId))
            {
                ModelState.AddModelError(nameof(model.Username), "This username is already taken.");
            }

            if (await _users.IsEmailTakenAsync(model.Email, excludeId))
            {
                ModelState.AddModelError(nameof(model.Email), "This email address is already in use.");
            }

            if (isCreate && string.IsNullOrWhiteSpace(model.Password))
            {
                ModelState.AddModelError(nameof(model.Password), "Password is required.");
            }

            if (!string.IsNullOrEmpty(model.Password))
            {
                if (string.IsNullOrWhiteSpace(model.Password) || model.Password.Length < 8)
                {
                    ModelState.AddModelError(nameof(model.Password), "Password must be at least 8 characters long.");
                }

                if (!string.Equals(model.Password, model.ConfirmPassword, StringComparison.Ordinal))
                {
                    ModelState.AddModelError(nameof(model.ConfirmPassword), "Passwords do not match.");
                }
            }
        }

        private static string NormalizeRole(string role)
        {
            return UserViewModel.Roles.First(r => string.Equals(r, role, StringComparison.OrdinalIgnoreCase));
        }
    }
}
