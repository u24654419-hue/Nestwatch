using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace The Household Au Pair.Models;

public class UserAccount
{
    private const string StoreKey = "users";
    private static readonly object FileLock = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private static List<UserAccount>? _cachedUsers;

    public static string FilePath => Path.Combine(The Household Au PairStore.ResolveDataDirectory(), "users.json");

    public static List<UserAccount> RegisteredUsers
    {
        get
        {
            lock (FileLock)
            {
                _cachedUsers ??= LoadUsers();
                return _cachedUsers;
            }
        }
    }

    public int Id { get; set; }

    [Required(ErrorMessage = "Please enter your full name.")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter your email address.")]
    [EmailAddress(ErrorMessage = "Please enter a valid email address.")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter a phone number.")]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please enter or detect your full street, suburb, and city.")]
    public string Location { get; set; } = string.Empty;

    public double? Latitude { get; set; }
    public double? Longitude { get; set; }

    [Required(ErrorMessage = "Please create a password.")]
    [MinLength(6, ErrorMessage = "Password must be at least 6 characters.")]
    public string Password { get; set; } = string.Empty;

    // "Admin", "Sitter", or "Customer"
    public string Role { get; set; } = "Customer";

    // Links a "Sitter" login to their SitterProfile Id
    public int? SitterProfileId { get; set; }

    // Sitter application fields when a Customer clicks "Become a Sitter"
    public bool HasPendingSitterRequest { get; set; }
    public int AppliedSitterAge { get; set; } = 25;
    public string AppliedSitterBio { get; set; } = string.Empty;
    public List<string> AppliedSittingTypes { get; set; } = new();
    public string AppliedPhotoUrl { get; set; } = string.Empty;
    public DateTime? AcceptedSitterTermsAt { get; set; }

    public static void ReloadFromDisk()
    {
        lock (FileLock)
        {
            _cachedUsers = LoadUsers();
        }
    }

    public static void AddUser(UserAccount user)
    {
        lock (FileLock)
        {
            _cachedUsers = LoadUsers();
            user.Id = _cachedUsers.Any() ? _cachedUsers.Max(u => u.Id) + 1 : 1;
            user.FullName = user.FullName.Trim();
            user.Email = user.Email.Trim();
            user.PhoneNumber = user.PhoneNumber.Trim();
            user.Location = user.Location.Trim();
            if (string.IsNullOrWhiteSpace(user.Role))
            {
                user.Role = "Customer";
            }

            _cachedUsers.Add(user);
            SaveUsersLocked();
        }
    }

    public static void UpdateUserLocation(int userId, string location, double? latitude, double? longitude)
    {
        lock (FileLock)
        {
            _cachedUsers = LoadUsers();
            var user = _cachedUsers.FirstOrDefault(u => u.Id == userId);
            if (user is not null && !string.IsNullOrWhiteSpace(location))
            {
                user.Location = location.Trim();
                if (latitude is not null && longitude is not null)
                {
                    user.Latitude = latitude;
                    user.Longitude = longitude;
                }
                SaveUsersLocked();
            }
        }
    }

    public static void SubmitSitterApplication(
        int userId,
        int age,
        string bio,
        List<string> sittingTypes,
        string? updatedLocation = null,
        double? latitude = null,
        double? longitude = null,
        string? photoUrl = null)
    {
        lock (FileLock)
        {
            _cachedUsers = LoadUsers();
            var user = _cachedUsers.FirstOrDefault(u => u.Id == userId);
            if (user is not null)
            {
                user.HasPendingSitterRequest = true;
                user.AppliedSitterAge = Math.Clamp(age, 18, 85);
                user.AppliedSitterBio = bio.Trim();
                user.AppliedSittingTypes = sittingTypes;
                user.AcceptedSitterTermsAt = DateTime.Now;
                if (!string.IsNullOrWhiteSpace(photoUrl))
                {
                    user.AppliedPhotoUrl = photoUrl;
                }
                if (!string.IsNullOrWhiteSpace(updatedLocation))
                {
                    user.Location = updatedLocation.Trim();
                }
                if (latitude is not null && longitude is not null)
                {
                    user.Latitude = latitude;
                    user.Longitude = longitude;
                }
                SaveUsersLocked();
            }
        }
    }

    public static void DismissSitterApplication(int userId)
    {
        lock (FileLock)
        {
            _cachedUsers = LoadUsers();
            var user = _cachedUsers.FirstOrDefault(u => u.Id == userId);
            if (user is not null)
            {
                user.HasPendingSitterRequest = false;
                SaveUsersLocked();
            }
        }
    }

    public static void UpdateUserRole(int userId, string newRole, int? sitterProfileId)
    {
        lock (FileLock)
        {
            _cachedUsers = LoadUsers();
            var user = _cachedUsers.FirstOrDefault(u => u.Id == userId);
            if (user is not null)
            {
                user.Role = newRole;
                user.HasPendingSitterRequest = false;
                user.SitterProfileId = newRole.Equals("Sitter", StringComparison.OrdinalIgnoreCase)
                    ? sitterProfileId
                    : null;
                SaveUsersLocked();
            }
        }
    }

    public static void DeleteUser(int userId)
    {
        lock (FileLock)
        {
            _cachedUsers = LoadUsers();
            var user = _cachedUsers.FirstOrDefault(u => u.Id == userId);
            if (user is not null)
            {
                _cachedUsers.Remove(user);
                SaveUsersLocked();
            }
        }
    }

    public static void SaveUsers()
    {
        lock (FileLock)
        {
            SaveUsersLocked();
        }
    }

    private static void SaveUsersLocked()
    {
        if (_cachedUsers is null) return;
        var json = JsonSerializer.Serialize(_cachedUsers, JsonOptions);

        if (CloudDb.IsConfigured)
        {
            CloudDb.SaveJson(StoreKey, json);
        }

        try
        {
            File.WriteAllText(FilePath, json);
        }
        catch
        {
            // Ignore local transient locks
        }
    }

    private static List<UserAccount> LoadUsers()
    {
        if (CloudDb.IsConfigured)
        {
            var cloudJson = CloudDb.LoadJson(StoreKey);
            if (!string.IsNullOrWhiteSpace(cloudJson))
            {
                try
                {
                    var cloudLoaded = JsonSerializer.Deserialize<List<UserAccount>>(cloudJson, JsonOptions);
                    if (cloudLoaded is not null && cloudLoaded.Count > 0)
                    {
                        return cloudLoaded;
                    }
                }
                catch
                {
                    // Fall through if payload is unreadable
                }
            }
        }

        try
        {
            if (File.Exists(FilePath))
            {
                var json = File.ReadAllText(FilePath);
                var loaded = JsonSerializer.Deserialize<List<UserAccount>>(json, JsonOptions);
                if (loaded is not null && loaded.Count > 0)
                {
                    if (CloudDb.IsConfigured)
                    {
                        CloudDb.SaveJson(StoreKey, JsonSerializer.Serialize(loaded, JsonOptions));
                    }
                    return loaded;
                }
            }
        }
        catch
        {
            // Fall back to starter admin account
        }

        var defaults = new List<UserAccount>
        {
            new()
            {
                Id = 1,
                FullName = "Luke Janse van Rensburg",
                Email = "u24654419@tuks.co.za",
                PhoneNumber = "0646633375",
                Location = "Lynda Place, Erasmusrand, Pretoria, 0048",
                Password = "LukeJvR324@",
                Role = "Admin"
            }
        };

        _cachedUsers = defaults;
        SaveUsersLocked();
        return defaults;
    }
}