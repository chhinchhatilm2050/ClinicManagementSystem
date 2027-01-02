using System.Text.RegularExpressions;
using ClinicManagementSystem.Models;
using ClinicManagementSystem.Models.ViewModels;
using MongoDB.Bson;
using MongoDB.Driver;

namespace ClinicManagementSystem.Services
{
    public class UserService
    {
        private readonly MongoDbService _db;

        public UserService(MongoDbService db)
        {
            _db = db;
        }

        private IMongoCollection<User> Users => _db.GetCollection<User>("users");

        public async Task<List<User>> GetAllAsync()
        {
            return await Users
                .Find(_ => true)
                .SortBy(u => u.FullName)
                .ToListAsync();
        }

        public async Task<User?> FindByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return null;
            }

            return await Users.Find(u => u.Id == id).FirstOrDefaultAsync();
        }

        public async Task<User?> FindByLoginAsync(string identifier)
        {
            var trimmed = identifier.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return null;
            }

            var pattern = new BsonRegularExpression("^" + Regex.Escape(trimmed) + "$", "i");
            var filter = Builders<User>.Filter.Or(
                Builders<User>.Filter.Regex(u => u.Username, pattern),
                Builders<User>.Filter.Regex(u => u.Email, pattern));

            return await Users.Find(filter).FirstOrDefaultAsync();
        }

        public async Task<bool> IsUsernameTakenAsync(string? username, string? excludeId = null)
        {
            var trimmed = username?.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return false;
            }

            var users = await Users.Find(_ => true).ToListAsync();
            return users.Any(u =>
                !string.Equals(u.Id, excludeId, StringComparison.Ordinal) &&
                string.Equals(u.Username.Trim(), trimmed, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<bool> IsEmailTakenAsync(string? email, string? excludeId = null)
        {
            var trimmed = email?.Trim();
            if (string.IsNullOrWhiteSpace(trimmed))
            {
                return false;
            }

            var users = await Users.Find(_ => true).ToListAsync();
            return users.Any(u =>
                !string.Equals(u.Id, excludeId, StringComparison.Ordinal) &&
                string.Equals(u.Email.Trim(), trimmed, StringComparison.OrdinalIgnoreCase));
        }

        public async Task<User> CreateAsync(UserViewModel model)
        {
            var user = new User
            {
                Id = ObjectId.GenerateNewId().ToString(),
                FullName = model.FullName.Trim(),
                Username = model.Username.Trim(),
                Email = model.Email.Trim(),
                PasswordHash = PasswordHasher.HashPassword(model.Password ?? string.Empty),
                Role = model.Role,
                IsActive = model.IsActive,
                CreatedAt = DateTime.UtcNow
            };

            await Users.InsertOneAsync(user);
            return user;
        }

        public async Task<bool> UpdateAsync(string id, UserViewModel model)
        {
            var existing = await FindByIdAsync(id);
            if (existing == null)
            {
                return false;
            }

            existing.FullName = model.FullName.Trim();
            existing.Username = model.Username.Trim();
            existing.Email = model.Email.Trim();
            existing.Role = model.Role;
            existing.IsActive = model.IsActive;

            if (!string.IsNullOrEmpty(model.Password))
            {
                existing.PasswordHash = PasswordHasher.HashPassword(model.Password);
            }

            var result = await Users.ReplaceOneAsync(u => u.Id == id, existing);
            return result.MatchedCount > 0;
        }

        public async Task<bool> SetActiveAsync(string id, bool isActive)
        {
            var result = await Users.UpdateOneAsync(
                u => u.Id == id,
                Builders<User>.Update.Set(u => u.IsActive, isActive));

            return result.MatchedCount > 0;
        }

        public async Task<bool> DeleteAsync(string id)
        {
            if (!ObjectId.TryParse(id, out _))
            {
                return false;
            }

            var result = await Users.DeleteOneAsync(u => u.Id == id);
            return result.DeletedCount > 0;
        }

        public async Task<int> CountActiveAdminsAsync(string? excludeUserId = null)
        {
            var users = await Users.Find(_ => true).ToListAsync();
            return users.Count(u =>
                !string.Equals(u.Id, excludeUserId, StringComparison.Ordinal) &&
                u.IsActive &&
                string.Equals(u.Role, "Admin", StringComparison.OrdinalIgnoreCase));
        }
    }
}
