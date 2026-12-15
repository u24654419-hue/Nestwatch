using System.Text.Json;
using System.Text.RegularExpressions;

namespace NestWatch.Models;

public static class NestWatchPricing
{
    public const double FreeTravelKm = 10.0;
    public const decimal PricePerKmAfterFree = 3.50m;
    public const decimal DepositPercentage = 0.50m;

    public static decimal GetHourlyRate(string sittingType)
    {
        return sittingType switch
        {
            "Child Sitting" => 120.00m,
            "Dog Sitting" => 95.00m,
            "House Sitting" => 110.00m,
            _ => 100.00m
        };
    }

    public static decimal GetDailyStayRate(string sittingType, string stayType)
    {
        bool isDayOnly = !string.IsNullOrWhiteSpace(stayType) &&
                         stayType.Contains("Day", StringComparison.OrdinalIgnoreCase) &&
                         !stayType.Contains("Overnight", StringComparison.OrdinalIgnoreCase);

        if (isDayOnly)
        {
            return sittingType switch
            {
                "Child Sitting" => 450.00m,
                "Dog Sitting" => 300.00m,
                "House Sitting" => 350.00m,
                _ => 350.00m
            };
        }

        return sittingType switch
        {
            "Child Sitting" => 650.00m,
            "Dog Sitting" => 450.00m,
            "House Sitting" => 500.00m,
            _ => 500.00m
        };
    }

    public static double CalculateDistanceKm(double? lat1, double? lon1, double? lat2, double? lon2)
    {
        if (lat1 is null || lon1 is null || lat2 is null || lon2 is null)
            return 0.0;

        const double R = 6371.0;
        double dLat = DegreesToRadians(lat2.Value - lat1.Value);
        double dLon = DegreesToRadians(lon2.Value - lon1.Value);

        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(DegreesToRadians(lat1.Value)) * Math.Cos(DegreesToRadians(lat2.Value)) *
                   Math.Sin(dLon / 2) * Math.Sin(dLon / 2);

        double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(R * c, 1);
    }

    private static double DegreesToRadians(double deg) => deg * (Math.PI / 180.0);

    public static BookingQuote CalculateQuote(
        string sittingType,
        string stayType,
        double distanceKm,
        DateOnly startDate,
        DateOnly endDate)
    {
        if (endDate < startDate) endDate = startDate;
        int days = (endDate.DayNumber - startDate.DayNumber) + 1;

        decimal dailyRate = GetDailyStayRate(sittingType, stayType);
        decimal staySubtotal = dailyRate * days;

        double totalDistance = Math.Max(0.0, Math.Round(distanceKm, 1));
        double freeDistance = Math.Min(totalDistance, FreeTravelKm);
        double chargeableDistance = Math.Max(0.0, Math.Round(totalDistance - FreeTravelKm, 1));
        decimal distanceFee = Math.Round((decimal)chargeableDistance * PricePerKmAfterFree, 2);

        decimal totalAmount = staySubtotal + distanceFee;
        decimal depositAmount = Math.Round(totalAmount * DepositPercentage, 2);
        decimal balanceDue = totalAmount - depositAmount;

        return new BookingQuote
        {
            SittingType = sittingType,
            StayType = string.IsNullOrWhiteSpace(stayType) ? "Overnight Stay" : stayType,
            Days = days,
            HoursPerDay = 8,
            TotalHours = days * 8,
            HourlyRate = GetHourlyRate(sittingType),
            DailyStayRate = dailyRate,
            StaySubtotal = staySubtotal,
            SittingSubtotal = staySubtotal,
            TotalDistanceKm = totalDistance,
            FreeDistanceKm = freeDistance,
            ChargeableDistanceKm = chargeableDistance,
            DistanceFee = distanceFee,
            TravelFee = distanceFee,
            TotalAmount = totalAmount,
            DepositAmount = depositAmount,
            BalanceDue = balanceDue
        };
    }

    public static BookingQuote CalculateQuote(
        string sittingType,
        DateOnly startDate,
        DateOnly endDate,
        int hoursPerDay,
        double distanceKm)
    {
        if (endDate < startDate) endDate = startDate;
        int days = (endDate.DayNumber - startDate.DayNumber) + 1;
        int safeHours = Math.Clamp(hoursPerDay, 1, 24);
        int totalHours = days * safeHours;

        decimal hourlyRate = GetHourlyRate(sittingType);
        decimal sittingSubtotal = totalHours * hourlyRate;

        double totalDistance = Math.Max(0.0, Math.Round(distanceKm, 1));
        double freeDistance = Math.Min(totalDistance, FreeTravelKm);
        double chargeableDistance = Math.Max(0.0, Math.Round(totalDistance - FreeTravelKm, 1));
        decimal travelFee = Math.Round((decimal)chargeableDistance * PricePerKmAfterFree, 2);

        decimal totalAmount = sittingSubtotal + travelFee;
        decimal depositAmount = Math.Round(totalAmount * DepositPercentage, 2);

        return new BookingQuote
        {
            SittingType = sittingType,
            StayType = "Hourly Sitting",
            Days = days,
            HoursPerDay = safeHours,
            TotalHours = totalHours,
            HourlyRate = hourlyRate,
            DailyStayRate = hourlyRate * safeHours,
            StaySubtotal = sittingSubtotal,
            SittingSubtotal = sittingSubtotal,
            TotalDistanceKm = totalDistance,
            FreeDistanceKm = freeDistance,
            ChargeableDistanceKm = chargeableDistance,
            DistanceFee = travelFee,
            TravelFee = travelFee,
            TotalAmount = totalAmount,
            DepositAmount = depositAmount,
            BalanceDue = totalAmount - depositAmount
        };
    }
}

public class BookingQuote
{
    public string SittingType { get; set; } = string.Empty;
    public string StayType { get; set; } = string.Empty;
    public int Days { get; set; }
    public int HoursPerDay { get; set; }
    public int TotalHours { get; set; }
    public decimal HourlyRate { get; set; }
    public decimal DailyStayRate { get; set; }
    public decimal StaySubtotal { get; set; }
    public decimal SittingSubtotal { get; set; }
    public double TotalDistanceKm { get; set; }
    public double FreeDistanceKm { get; set; }
    public double ChargeableDistanceKm { get; set; }
    public decimal DistanceFee { get; set; }
    public decimal TravelFee { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal BalanceDue { get; set; }
}

public class SitterProfile
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; } = 25;
    public double Rating { get; set; } = 5.0;
    public int ReviewCount { get; set; } = 0;
    public List<string> SittingTypes { get; set; } = new();
    public string Location { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public string DateAvailable { get; set; } = string.Empty;
    public List<DateOnly> AvailableDates { get; set; } = new();
    public string Bio { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;
}

public class SittingBooking
{
    private int _sitterId;

    public int Id { get; set; }
    public SitterProfile Sitter { get; set; } = new();

    public int SitterId
    {
        get => _sitterId != 0 ? _sitterId : (Sitter?.Id ?? 0);
        set
        {
            _sitterId = value;
            if (Sitter is not null && Sitter.Id == 0)
            {
                Sitter.Id = value;
            }
        }
    }

    public int? CustomerUserId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerLocation { get; set; } = string.Empty;
    public string SittingType { get; set; } = string.Empty;
    public string StayType { get; set; } = string.Empty;
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public int HoursPerDay { get; set; } = 8;
    public string ScheduledDate { get; set; } = string.Empty;
    public double DistanceKm { get; set; }
    public string DistanceOption { get; set; } = string.Empty;
    public decimal TravelFee { get; set; }
    public decimal TotalPrice { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal BalanceDue { get; set; }
    public string Notes { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public bool CancellationRequested { get; set; }
    public string? CancellationReason { get; set; }
    public int? UserRating { get; set; }
    public string? UserReview { get; set; }
}

public class ChatMessage
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int SenderUserId { get; set; }
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.Now;
}

public static class NestWatchStore
{
    private const string SittersStoreKey = "sitters";
    private const string BookingsStoreKey = "bookings";
    private const string MessagesStoreKey = "messages";

    private static readonly object StoreLock = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private static List<SitterProfile>? _sitters;
    private static List<SittingBooking>? _bookings;
    private static List<ChatMessage>? _messages;

    public static string ResolveDataDirectory()
    {
        var dir = AppContext.BaseDirectory;
        var projectDir = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(projectDir, "BlazorApp1.csproj")))
        {
            return projectDir;
        }
        return dir;
    }

    public static string SittersFilePath => Path.Combine(ResolveDataDirectory(), "sitters.json");
    public static string BookingsFilePath => Path.Combine(ResolveDataDirectory(), "bookings.json");
    public static string MessagesFilePath => Path.Combine(ResolveDataDirectory(), "messages.json");

    public static List<SitterProfile> Sitters
    {
        get
        {
            lock (StoreLock)
            {
                _sitters ??= LoadSitters();
                return _sitters;
            }
        }
    }

    public static List<SittingBooking> Bookings
    {
        get
        {
            lock (StoreLock)
            {
                _bookings ??= LoadBookings();
                return _bookings;
            }
        }
    }

    public static List<ChatMessage> Messages
    {
        get
        {
            lock (StoreLock)
            {
                _messages ??= LoadMessages();
                return _messages;
            }
        }
    }

    public static void ReloadAll()
    {
        lock (StoreLock)
        {
            _sitters = LoadSitters();
            _bookings = LoadBookings();
            _messages = LoadMessages();
        }
    }

    public static void SaveSitters()
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            SaveSittersLocked();
        }
    }

    public static void SaveBookings()
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            SaveBookingsLocked();
        }
    }

    public static void SaveMessages()
    {
        lock (StoreLock)
        {
            _messages ??= LoadMessages();
            SaveMessagesLocked();
        }
    }

    public static SitterProfile GetSitterById(int sitterId)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            return _sitters.FirstOrDefault(s => s.Id == sitterId) ?? new SitterProfile { Id = sitterId };
        }
    }

    public static SitterProfile EnsureSitterProfileForUser(UserAccount user)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();

            SitterProfile? existing = null;
            if (user.SitterProfileId is not null)
            {
                existing = _sitters.FirstOrDefault(s => s.Id == user.SitterProfileId.Value);
            }

            existing ??= _sitters.FirstOrDefault(s =>
                s.Name.Equals(user.FullName, StringComparison.OrdinalIgnoreCase));

            var photo = !string.IsNullOrWhiteSpace(user.AppliedPhotoUrl)
                ? user.AppliedPhotoUrl
                : CreateAvatar("#0f766e", "#fde68a", "#1e293b", GetInitials(user.FullName));

            if (existing is not null)
            {
                existing.Name = user.FullName;
                existing.Location = string.IsNullOrWhiteSpace(user.Location) ? existing.Location : user.Location;
                existing.Latitude = user.Latitude ?? existing.Latitude;
                existing.Longitude = user.Longitude ?? existing.Longitude;
                if (user.AppliedSitterAge >= 18) existing.Age = user.AppliedSitterAge;
                if (!string.IsNullOrWhiteSpace(user.AppliedSitterBio)) existing.Bio = user.AppliedSitterBio;
                if (user.AppliedSittingTypes.Count > 0) existing.SittingTypes = new List<string>(user.AppliedSittingTypes);
                if (!string.IsNullOrWhiteSpace(user.AppliedPhotoUrl)) existing.PhotoUrl = user.AppliedPhotoUrl;

                SaveSittersLocked();
                return existing;
            }

            int nextId = _sitters.Any() ? _sitters.Max(s => s.Id) + 1 : 1;
            var created = new SitterProfile
            {
                Id = nextId,
                Name = user.FullName,
                Age = user.AppliedSitterAge >= 18 ? user.AppliedSitterAge : 25,
                Rating = 5.0,
                ReviewCount = 0,
                SittingTypes = user.AppliedSittingTypes.Count > 0
                    ? new List<string>(user.AppliedSittingTypes)
                    : new List<string> { "Child Sitting", "Dog Sitting", "House Sitting" },
                Location = string.IsNullOrWhiteSpace(user.Location) ? "Pretoria" : user.Location,
                Latitude = user.Latitude,
                Longitude = user.Longitude,
                DateAvailable = "Open — set dates in Sitter Portal",
                AvailableDates = new List<DateOnly>(),
                Bio = string.IsNullOrWhiteSpace(user.AppliedSitterBio)
                    ? $"Verified NestWatch sitter based in {user.Location}."
                    : user.AppliedSitterBio,
                PhotoUrl = photo
            };

            _sitters.Add(created);
            SaveSittersLocked();
            return created;
        }
    }

    public static void UpdateSitterProfile(
        int sitterId,
        int age,
        string bio,
        List<string> sittingTypes,
        string? location = null,
        double? latitude = null,
        double? longitude = null,
        string? photoUrl = null)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var sitter = _sitters.FirstOrDefault(s => s.Id == sitterId);
            if (sitter is not null)
            {
                sitter.Age = Math.Clamp(age, 18, 85);
                sitter.Bio = bio?.Trim() ?? string.Empty;
                sitter.SittingTypes = sittingTypes is not null ? new List<string>(sittingTypes) : new List<string>();
                if (!string.IsNullOrWhiteSpace(location))
                    sitter.Location = location.Trim();
                if (latitude is not null && longitude is not null)
                {
                    sitter.Latitude = latitude;
                    sitter.Longitude = longitude;
                }
                if (!string.IsNullOrWhiteSpace(photoUrl))
                    sitter.PhotoUrl = photoUrl;

                SaveSittersLocked();
            }
        }
    }

    public static void UpdateSitterProfile(int sitterId, int age, string location, string bio, List<string> sittingTypes)
        => UpdateSitterProfile(sitterId, age, bio, sittingTypes, location);

    public static void UpdateSitterProfile(int sitterId, string name, int age, string location, string bio, List<string> sittingTypes)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var sitter = _sitters.FirstOrDefault(s => s.Id == sitterId);
            if (sitter is not null && !string.IsNullOrWhiteSpace(name))
            {
                sitter.Name = name.Trim();
            }
        }
        UpdateSitterProfile(sitterId, age, bio, sittingTypes, location);
    }

    public static void UpdateSitterAvailableDates(int sitterId, IEnumerable<DateOnly> dates)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var sitter = _sitters.FirstOrDefault(s => s.Id == sitterId);
            if (sitter is not null)
            {
                sitter.AvailableDates = dates
                    .Distinct()
                    .OrderBy(d => d)
                    .ToList();
                sitter.DateAvailable = FormatOpenAvailableDates(sitter, includeYear: true, fallbackText: "No open dates available");
                SaveSittersLocked();
            }
        }
    }

    public static void UpdateSitterPhoto(int sitterProfileId, string photoUrl)
    {
        if (string.IsNullOrWhiteSpace(photoUrl)) return;

        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var sitter = _sitters.FirstOrDefault(s => s.Id == sitterProfileId);
            if (sitter is not null)
            {
                sitter.PhotoUrl = photoUrl;
                SaveSittersLocked();
            }

            _bookings ??= LoadBookings();
            bool updatedBookings = false;
            foreach (var booking in _bookings.Where(b => b.SitterId == sitterProfileId))
            {
                booking.Sitter.PhotoUrl = photoUrl;
                updatedBookings = true;
            }
            if (updatedBookings)
            {
                SaveBookingsLocked();
            }
        }
    }

    public static void RemoveSitterProfile(int? sitterProfileId)
    {
        if (sitterProfileId is null) return;

        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var target = _sitters.FirstOrDefault(s => s.Id == sitterProfileId.Value);
            if (target is not null)
            {
                _sitters.Remove(target);
                SaveSittersLocked();
            }
        }
    }

    public static void SyncSittersWithUsers(IEnumerable<UserAccount> users)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            bool changed = false;

            foreach (var user in users.Where(u => u.Role.Equals("Sitter", StringComparison.OrdinalIgnoreCase)))
            {
                var profile = EnsureSitterProfileForUser(user);
                if (user.SitterProfileId != profile.Id)
                {
                    user.SitterProfileId = profile.Id;
                    changed = true;
                }
            }

            if (changed)
            {
                UserAccount.SaveUsers();
            }
        }
    }

    public static bool AreDatesAvailable(int sitterId, DateOnly startDate, DateOnly endDate)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var sitter = _sitters.FirstOrDefault(s => s.Id == sitterId);
            if (sitter is null) return false;
            if (sitter.AvailableDates is null || sitter.AvailableDates.Count == 0) return true;
            if (endDate < startDate) endDate = startDate;

            var availableSet = sitter.AvailableDates.ToHashSet();
            for (var d = startDate; d <= endDate; d = d.AddDays(1))
            {
                if (!availableSet.Contains(d))
                    return false;
            }
            return true;
        }
    }

    public static bool AreDatesAvailable(SitterProfile sitter, DateOnly startDate, DateOnly endDate)
        => AreDatesAvailable(sitter.Id, startDate, endDate);

    public static bool HasDateConflict(int sitterId, DateOnly startDate, DateOnly endDate)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            if (endDate < startDate) endDate = startDate;

            return _bookings.Any(b =>
                b.SitterId == sitterId &&
                !b.IsCompleted &&
                startDate <= b.EndDate &&
                endDate >= b.StartDate);
        }
    }

    public static bool HasDateConflict(SitterProfile sitter, DateOnly startDate, DateOnly endDate)
        => HasDateConflict(sitter.Id, startDate, endDate);

    public static List<DateOnly> GetOpenAvailableDates(int sitterId, IEnumerable<DateOnly>? availableDates = null)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            _bookings ??= LoadBookings();

            var sourceDates = availableDates
                ?? _sitters.FirstOrDefault(s => s.Id == sitterId)?.AvailableDates
                ?? Enumerable.Empty<DateOnly>();

            var activeBookings = _bookings
                .Where(b => b.SitterId == sitterId && !b.IsCompleted)
                .ToList();

            return sourceDates
                .Distinct()
                .Where(d => !activeBookings.Any(b => d >= b.StartDate && d <= b.EndDate))
                .OrderBy(d => d)
                .ToList();
        }
    }

    public static List<DateOnly> GetOpenAvailableDates(SitterProfile sitter)
        => GetOpenAvailableDates(sitter.Id, sitter.AvailableDates);

    public static List<DateOnly> GetOpenAvailableDates(int sitterId, DateOnly minDate)
        => GetOpenAvailableDates(sitterId).Where(d => d >= minDate).ToList();

    public static List<DateOnly> GetOpenAvailableDates(SitterProfile sitter, DateOnly minDate)
        => GetOpenAvailableDates(sitter.Id, sitter.AvailableDates).Where(d => d >= minDate).ToList();

    public static string FormatOpenAvailableDates(SitterProfile sitter, bool includeYear = true, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, sitter.AvailableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: includeYear);
    }

    public static string FormatOpenAvailableDates(int sitterId, bool includeYear = true, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), includeYear, fallbackText);

    public static string FormatOpenAvailableDates(SitterProfile sitter, int maxRanges, bool includeYear = true, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, sitter.AvailableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges, includeYear);
    }

    public static string FormatOpenAvailableDates(int sitterId, int maxRanges, bool includeYear = true, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), maxRanges, includeYear, fallbackText);

    public static string FormatOpenAvailableDates(SitterProfile sitter, DateOnly minDate, bool includeYear = true, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, minDate);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: includeYear);
    }

    public static string FormatOpenAvailableDates(int sitterId, DateOnly minDate, bool includeYear = true, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), minDate, includeYear, fallbackText);

    public static string FormatOpenAvailableDates(SitterProfile sitter, IEnumerable<DateOnly> availableDates, bool includeYear = true, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, availableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: includeYear);
    }

    public static string FormatOpenAvailableDates(int sitterId, IEnumerable<DateOnly> availableDates, bool includeYear = true, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), availableDates, includeYear, fallbackText);

    public static string FormatOpenAvailableDates(SitterProfile sitter, string? fallbackText, bool includeYear = true)
        => FormatOpenAvailableDates(sitter, includeYear, fallbackText);

    public static string FormatOpenAvailableDates(int sitterId, string? fallbackText, bool includeYear = true)
        => FormatOpenAvailableDates(GetSitterById(sitterId), includeYear, fallbackText);

    private static string FormatDateRanges(List<DateOnly> sortedDates, int? maxRanges, bool includeYear = true)
    {
        var ranges = new List<string>();
        int i = 0;

        while (i < sortedDates.Count)
        {
            var start = sortedDates[i];
            var end = start;

            while (i + 1 < sortedDates.Count && sortedDates[i + 1] == end.AddDays(1))
            {
                i++;
                end = sortedDates[i];
            }

            if (start == end)
            {
                ranges.Add(includeYear ? start.ToString("dd MMM yyyy") : start.ToString("dd MMM"));
            }
            else if (!includeYear)
            {
                ranges.Add($"{start:dd MMM} – {end:dd MMM}");
            }
            else if (start.Year == end.Year)
            {
                ranges.Add($"{start:dd MMM} – {end:dd MMM yyyy}");
            }
            else
            {
                ranges.Add($"{start:dd MMM yyyy} – {end:dd MMM yyyy}");
            }

            i++;
        }

        if (maxRanges.HasValue && ranges.Count > maxRanges.Value)
        {
            int extra = ranges.Count - maxRanges.Value;
            return $"{string.Join(", ", ranges.Take(maxRanges.Value))} (+{extra} more)";
        }

        return string.Join(", ", ranges);
    }

    public static SittingBooking RequestSitter(
        SitterProfile sitter,
        string sittingType,
        string stayType,
        double distanceKm,
        DateOnly startDate,
        DateOnly endDate,
        string notes,
        UserAccount? customer = null)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            if (endDate < startDate) endDate = startDate;

            var quote = NestWatchPricing.CalculateQuote(sittingType, stayType, distanceKm, startDate, endDate);
            string scheduledLabel = startDate == endDate
                ? startDate.ToString("dd MMM yyyy")
                : $"{startDate:dd MMM yyyy} – {endDate:dd MMM yyyy}";

            string distanceLabel = quote.ChargeableDistanceKm > 0
                ? $"{quote.TotalDistanceKm:0.0} km ({quote.ChargeableDistanceKm:0.0} km beyond 10 km free)"
                : $"{quote.TotalDistanceKm:0.0} km (Within 10 km free)";

            int nextId = _bookings.Any() ? _bookings.Max(b => b.Id) + 1 : 101;
            var booking = new SittingBooking
            {
                Id = nextId,
                SitterId = sitter.Id,
                Sitter = sitter,
                CustomerUserId = customer?.Id,
                CustomerName = customer?.FullName ?? "Client",
                CustomerEmail = customer?.Email ?? string.Empty,
                CustomerPhone = customer?.PhoneNumber ?? string.Empty,
                CustomerLocation = customer?.Location ?? string.Empty,
                SittingType = sittingType,
                StayType = quote.StayType,
                StartDate = startDate,
                EndDate = endDate,
                HoursPerDay = quote.HoursPerDay,
                ScheduledDate = scheduledLabel,
                DistanceKm = quote.TotalDistanceKm,
                DistanceOption = distanceLabel,
                TravelFee = quote.DistanceFee,
                TotalPrice = quote.TotalAmount,
                DepositAmount = quote.DepositAmount,
                BalanceDue = quote.BalanceDue,
                Notes = string.IsNullOrWhiteSpace(notes) ? "Standard sitting request." : notes.Trim(),
                IsCompleted = false
            };

            _bookings.Insert(0, booking);
            SaveBookingsLocked();
            return booking;
        }
    }

    public static SittingBooking RequestSitter(
        SitterProfile sitter,
        string sittingType,
        DateOnly startDate,
        DateOnly endDate,
        int hoursPerDay,
        double distanceKm,
        string notes,
        UserAccount? customer = null)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            if (endDate < startDate) endDate = startDate;

            var quote = NestWatchPricing.CalculateQuote(sittingType, startDate, endDate, hoursPerDay, distanceKm);
            string scheduledLabel = startDate == endDate
                ? startDate.ToString("dd MMM yyyy")
                : $"{startDate:dd MMM yyyy} – {endDate:dd MMM yyyy}";

            string distanceLabel = quote.ChargeableDistanceKm > 0
                ? $"{quote.TotalDistanceKm:0.0} km ({quote.ChargeableDistanceKm:0.0} km beyond 10 km free)"
                : $"{quote.TotalDistanceKm:0.0} km (Within 10 km free)";

            int nextId = _bookings.Any() ? _bookings.Max(b => b.Id) + 1 : 101;
            var booking = new SittingBooking
            {
                Id = nextId,
                SitterId = sitter.Id,
                Sitter = sitter,
                CustomerUserId = customer?.Id,
                CustomerName = customer?.FullName ?? "Client",
                CustomerEmail = customer?.Email ?? string.Empty,
                CustomerPhone = customer?.PhoneNumber ?? string.Empty,
                CustomerLocation = customer?.Location ?? string.Empty,
                SittingType = sittingType,
                StayType = quote.StayType,
                StartDate = startDate,
                EndDate = endDate,
                HoursPerDay = quote.HoursPerDay,
                ScheduledDate = scheduledLabel,
                DistanceKm = quote.TotalDistanceKm,
                DistanceOption = distanceLabel,
                TravelFee = quote.TravelFee,
                TotalPrice = quote.TotalAmount,
                DepositAmount = quote.DepositAmount,
                BalanceDue = quote.BalanceDue,
                Notes = string.IsNullOrWhiteSpace(notes) ? "Standard sitting request." : notes.Trim(),
                IsCompleted = false
            };

            _bookings.Insert(0, booking);
            SaveBookingsLocked();
            return booking;
        }
    }

    public static void CompleteBooking(int bookingId)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is not null)
            {
                booking.IsCompleted = true;
                SaveBookingsLocked();
            }
        }
    }

    public static void RequestCancellation(int bookingId, string? reason = null)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is not null && !booking.IsCompleted)
            {
                booking.CancellationRequested = true;
                booking.CancellationReason = string.IsNullOrWhiteSpace(reason)
                    ? "Client requested cancellation."
                    : reason.Trim();
                SaveBookingsLocked();
            }
        }
    }

    public static void ResolveCancellation(int bookingId, bool approve)
    {
        if (approve)
        {
            ApproveCancellation(bookingId);
        }
        else
        {
            DismissCancellationRequest(bookingId);
        }
    }

    public static void ApproveCancellation(int bookingId)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is not null)
            {
                _bookings.Remove(booking);
                SaveBookingsLocked();
            }
        }
    }

    public static void CancelBooking(int bookingId) => ApproveCancellation(bookingId);

    public static void DismissCancellationRequest(int bookingId)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is not null)
            {
                booking.CancellationRequested = false;
                booking.CancellationReason = null;
                SaveBookingsLocked();
            }
        }
    }

    public static void RateBooking(int bookingId, int stars, string? review)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            _sitters ??= LoadSitters();

            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is not null)
            {
                var liveSitter = _sitters.FirstOrDefault(s => s.Id == booking.SitterId) ?? booking.Sitter;
                if (booking.UserRating is null)
                {
                    double totalScore = (liveSitter.Rating * liveSitter.ReviewCount) + stars;
                    liveSitter.ReviewCount += 1;
                    liveSitter.Rating = Math.Round(totalScore / liveSitter.ReviewCount, 1);
                    booking.Sitter.Rating = liveSitter.Rating;
                    booking.Sitter.ReviewCount = liveSitter.ReviewCount;
                    SaveSittersLocked();
                }

                booking.UserRating = stars;
                booking.UserReview = review;
                SaveBookingsLocked();
            }
        }
    }

    public static List<ChatMessage> GetMessagesForBooking(int bookingId)
    {
        lock (StoreLock)
        {
            _messages ??= LoadMessages();
            return _messages
                .Where(m => m.BookingId == bookingId)
                .OrderBy(m => m.SentAt)
                .ToList();
        }
    }

    public static List<ChatMessage> GetMessagesForSitter(int sitterId)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            _messages ??= LoadMessages();

            var sitterBookingIds = _bookings
                .Where(b => b.SitterId == sitterId)
                .Select(b => b.Id)
                .ToHashSet();

            return _messages
                .Where(m => sitterBookingIds.Contains(m.BookingId))
                .OrderBy(m => m.SentAt)
                .ToList();
        }
    }

    public static bool ContainsBlockedNumbers(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return false;
        return Regex.IsMatch(text, @"\d");
    }

    public static string? SendBookingMessage(int bookingId, string senderName, string senderRole, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return "Please enter a message before sending.";

        if (ContainsBlockedNumbers(content))
            return "Numbers and phone digits are not allowed in messages.";

        lock (StoreLock)
        {
            _messages ??= LoadMessages();
            int nextId = _messages.Any() ? _messages.Max(m => m.Id) + 1 : 1;
            _messages.Add(new ChatMessage
            {
                Id = nextId,
                BookingId = bookingId,
                SenderUserId = 0,
                SenderName = string.IsNullOrWhiteSpace(senderName) ? "User" : senderName.Trim(),
                SenderRole = string.IsNullOrWhiteSpace(senderRole) ? "Customer" : senderRole.Trim(),
                Content = content.Trim(),
                SentAt = DateTime.Now
            });
            SaveMessagesLocked();
            return null;
        }
    }

    public static string? SendBookingMessage(int bookingId, int senderUserId, string senderName, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
            return "Please enter a message before sending.";

        if (ContainsBlockedNumbers(content))
            return "Numbers and phone digits are not allowed in messages.";

        lock (StoreLock)
        {
            _messages ??= LoadMessages();
            int nextId = _messages.Any() ? _messages.Max(m => m.Id) + 1 : 1;
            _messages.Add(new ChatMessage
            {
                Id = nextId,
                BookingId = bookingId,
                SenderUserId = senderUserId,
                SenderName = string.IsNullOrWhiteSpace(senderName) ? "User" : senderName.Trim(),
                SenderRole = "User",
                Content = content.Trim(),
                SentAt = DateTime.Now
            });
            SaveMessagesLocked();
            return null;
        }
    }

    public static bool SendBookingMessage(int bookingId, UserAccount sender, string content)
    {
        return SendBookingMessage(bookingId, sender.FullName, sender.Role, content) is null;
    }

    public static void DeleteMessage(int messageId)
    {
        lock (StoreLock)
        {
            _messages ??= LoadMessages();
            var target = _messages.FirstOrDefault(m => m.Id == messageId);
            if (target is not null)
            {
                _messages.Remove(target);
                SaveMessagesLocked();
            }
        }
    }

    private static void SaveSittersLocked()
    {
        if (_sitters is null) return;
        var json = JsonSerializer.Serialize(_sitters, JsonOptions);

        if (CloudDb.IsConfigured)
        {
            CloudDb.SaveJson(SittersStoreKey, json);
        }

        try
        {
            File.WriteAllText(SittersFilePath, json);
        }
        catch
        {
            // Ignore local transient locks
        }
    }

    private static List<SitterProfile> LoadSitters()
    {
        if (CloudDb.IsConfigured)
        {
            var cloudJson = CloudDb.LoadJson(SittersStoreKey);
            if (!string.IsNullOrWhiteSpace(cloudJson))
            {
                try
                {
                    var cloudLoaded = JsonSerializer.Deserialize<List<SitterProfile>>(cloudJson, JsonOptions);
                    if (cloudLoaded is not null)
                    {
                        return cloudLoaded;
                    }
                }
                catch
                {
                    // Fall through
                }
            }
        }

        try
        {
            if (File.Exists(SittersFilePath))
            {
                var json = File.ReadAllText(SittersFilePath);
                var loaded = JsonSerializer.Deserialize<List<SitterProfile>>(json, JsonOptions);
                if (loaded is not null)
                {
                    return loaded;
                }
            }
        }
        catch
        {
            // Ignore
        }

        return new List<SitterProfile>();
    }

    private static void SaveBookingsLocked()
    {
        if (_bookings is null) return;
        var json = JsonSerializer.Serialize(_bookings, JsonOptions);

        if (CloudDb.IsConfigured)
        {
            CloudDb.SaveJson(BookingsStoreKey, json);
        }

        try
        {
            File.WriteAllText(BookingsFilePath, json);
        }
        catch
        {
            // Ignore local transient locks
        }
    }

    private static List<SittingBooking> LoadBookings()
    {
        if (CloudDb.IsConfigured)
        {
            var cloudJson = CloudDb.LoadJson(BookingsStoreKey);
            if (!string.IsNullOrWhiteSpace(cloudJson))
            {
                try
                {
                    var cloudLoaded = JsonSerializer.Deserialize<List<SittingBooking>>(cloudJson, JsonOptions);
                    if (cloudLoaded is not null)
                    {
                        return cloudLoaded;
                    }
                }
                catch
                {
                    // Fall through
                }
            }
        }

        try
        {
            if (File.Exists(BookingsFilePath))
            {
                var json = File.ReadAllText(BookingsFilePath);
                var loaded = JsonSerializer.Deserialize<List<SittingBooking>>(json, JsonOptions);
                if (loaded is not null)
                {
                    return loaded;
                }
            }
        }
        catch
        {
            // Ignore
        }

        return new List<SittingBooking>();
    }

    private static void SaveMessagesLocked()
    {
        if (_messages is null) return;
        var json = JsonSerializer.Serialize(_messages, JsonOptions);

        if (CloudDb.IsConfigured)
        {
            CloudDb.SaveJson(MessagesStoreKey, json);
        }

        try
        {
            File.WriteAllText(MessagesFilePath, json);
        }
        catch
        {
            // Ignore local transient locks
        }
    }

    private static List<ChatMessage> LoadMessages()
    {
        if (CloudDb.IsConfigured)
        {
            var cloudJson = CloudDb.LoadJson(MessagesStoreKey);
            if (!string.IsNullOrWhiteSpace(cloudJson))
            {
                try
                {
                    var cloudLoaded = JsonSerializer.Deserialize<List<ChatMessage>>(cloudJson, JsonOptions);
                    if (cloudLoaded is not null)
                    {
                        return cloudLoaded;
                    }
                }
                catch
                {
                    // Fall through
                }
            }
        }

        try
        {
            if (File.Exists(MessagesFilePath))
            {
                var json = File.ReadAllText(MessagesFilePath);
                var loaded = JsonSerializer.Deserialize<List<ChatMessage>>(json, JsonOptions);
                if (loaded is not null)
                {
                    return loaded;
                }
            }
        }
        catch
        {
            // Ignore
        }

        return new List<ChatMessage>();
    }

    private static string GetInitials(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName)) return "NW";
        var parts = fullName.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 1) return parts[0][..1].ToUpperInvariant();
        return $"{char.ToUpperInvariant(parts[0][0])}{char.ToUpperInvariant(parts[^1][0])}";
    }

    private static string CreateAvatar(string bg, string skin, string hair, string initials)
    {
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='160' height='160' viewBox='0 0 160 160'>" +
                  $"<rect width='160' height='160' rx='24' fill='{bg}'/>" +
                  $"<circle cx='80' cy='58' r='28' fill='{skin}'/>" +
                  $"<path d='M52 54 C52 30 108 30 108 54 C102 42 58 42 52 54 Z' fill='{hair}'/>" +
                  $"<path d='M32 148 C36 108 124 108 128 148 Z' fill='{skin}' opacity='0.92'/>" +
                  $"<text x='80' y='138' font-family='Arial, sans-serif' font-size='20' font-weight='bold' fill='{bg}' text-anchor='middle'>{initials}</text>" +
                  $"</svg>";
        return "data:image/svg+xml;utf8," + Uri.EscapeDataString(svg);
    }
}