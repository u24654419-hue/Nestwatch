using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace NestWatch.Models;

public static class NestWatchPricing
{
    public const decimal DepositPercentage = 0.20m;
    public const decimal SitterSharePercentage = 0.80m;
    public const double FreeDistanceKm = 10.0;
    public const decimal PricePerKm = 3.50m;

    public static decimal GetBaseDailyRate(string sittingType, string stayType)
    {
        bool isSleepover = stayType.StartsWith("Sleepover", StringComparison.OrdinalIgnoreCase);

        return sittingType switch
        {
            "House Sitting" => isSleepover ? 550m : 300m,
            "Child Sitting" => isSleepover ? 650m : 380m,
            "Dog Sitting" => isSleepover ? 480m : 280m,
            _ => isSleepover ? 550m : 300m
        };
    }

    public static decimal GetFoodDailyRate(string foodOption) => 0m;

    public static decimal GetDistanceFee(double distanceKm)
    {
        double billableKm = Math.Max(0, distanceKm - FreeDistanceKm);
        return Math.Round((decimal)billableKm * PricePerKm, 2);
    }

    public static BookingQuote CalculateQuote(
        string sittingType,
        string stayType,
        double distanceKm,
        DateOnly startDate,
        DateOnly endDate)
        => CalculateQuote(sittingType, stayType, "Discussed between Sitter and Customer", distanceKm, startDate, endDate);

    public static BookingQuote CalculateQuote(
        string sittingType,
        string stayType,
        string foodOption,
        double distanceKm,
        DateOnly startDate,
        DateOnly endDate)
    {
        if (endDate < startDate) endDate = startDate;
        int days = (endDate.DayNumber - startDate.DayNumber) + 1;

        decimal dailyStayRate = GetBaseDailyRate(sittingType, stayType);
        decimal dailyFoodRate = GetFoodDailyRate(foodOption);
        decimal staySubtotal = dailyStayRate * days;
        decimal foodSubtotal = dailyFoodRate * days;
        double cleanKm = Math.Max(0, distanceKm);
        double billableKm = Math.Max(0, cleanKm - FreeDistanceKm);
        decimal distanceFee = GetDistanceFee(cleanKm);

        decimal total = staySubtotal + foodSubtotal + distanceFee;
        decimal deposit = Math.Round(total * DepositPercentage, 2);
        decimal balanceDue = total - deposit;
        decimal sitterPayout = Math.Round(total * SitterSharePercentage, 2);
        decimal adminShare = total - sitterPayout;

        return new BookingQuote
        {
            Days = days,
            DailyStayRate = dailyStayRate,
            DailyFoodRate = dailyFoodRate,
            StaySubtotal = staySubtotal,
            FoodSubtotal = foodSubtotal,
            DistanceKm = cleanKm,
            BillableDistanceKm = billableKm,
            PricePerKm = PricePerKm,
            DistanceFee = distanceFee,
            TotalAmount = total,
            DepositAmount = deposit,
            BalanceDue = balanceDue,
            SitterPayout = sitterPayout,
            AdminShare = adminShare
        };
    }
}

public class BookingQuote
{
    public int Days { get; set; }
    public decimal DailyStayRate { get; set; }
    public decimal DailyFoodRate { get; set; }
    public decimal StaySubtotal { get; set; }
    public decimal FoodSubtotal { get; set; }
    public double DistanceKm { get; set; }
    public double BillableDistanceKm { get; set; }
    public decimal PricePerKm { get; set; }
    public decimal DistanceFee { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal BalanceDue { get; set; }
    public decimal SitterPayout { get; set; }
    public decimal AdminShare { get; set; }
}

public class SitterProfile
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Age { get; set; }
    public double Rating { get; set; }
    public int ReviewCount { get; set; }
    public List<string> SittingTypes { get; set; } = new();
    public string Location { get; set; } = string.Empty;
    public double? Latitude { get; set; }
    public double? Longitude { get; set; }
    public List<DateOnly> AvailableDates { get; set; } = new();
    public string Bio { get; set; } = string.Empty;
    public string PhotoUrl { get; set; } = string.Empty;

    [JsonIgnore]
    public string DateAvailable =>
        NestWatchStore.FormatOpenAvailableDates(this, DateOnly.FromDateTime(DateTime.Today), "No open dates available");
}

public class SittingBooking
{
    public int Id { get; set; }
    public int SitterId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerLocation { get; set; } = string.Empty;
    public string SittingType { get; set; } = string.Empty;
    public string StayType { get; set; } = "2 Times Per Day Visit (No Sleepover)";
    public string FoodOption { get; set; } = "Discussed between Sitter and Customer";
    public double DistanceKm { get; set; }
    public string DistanceOption { get; set; } = "First 10 km free, then R 3.50/km";
    public decimal TotalPrice { get; set; }
    public decimal DepositAmount { get; set; }
    public bool AcceptedClientTerms { get; set; }
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    [JsonIgnore]
    public SitterProfile Sitter => NestWatchStore.GetSitterById(SitterId);

    [JsonIgnore]
    public string ScheduledDate => StartDate == EndDate
        ? StartDate.ToString("dd MMM yyyy")
        : $"{StartDate:dd MMM} – {EndDate:dd MMM yyyy}";

    public string Notes { get; set; } = string.Empty;
    public bool IsCompleted { get; set; }
    public int? UserRating { get; set; }
    public string? UserReview { get; set; }
    public bool CancellationRequested { get; set; }
    public string? CancellationReason { get; set; }
    public DateTime? CancellationRequestedAt { get; set; }
}

public class ChatMessage
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public int SitterId { get; set; }
    public string CustomerEmail { get; set; } = string.Empty;
    public string SenderName { get; set; } = string.Empty;
    public string SenderRole { get; set; } = string.Empty;
    public string Text { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.Now;
}

public static class NestWatchStore
{
    private static readonly object StoreLock = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private static List<SitterProfile>? _sitters;
    private static List<SittingBooking>? _bookings;
    private static List<ChatMessage>? _messages;

    public static string SittersFilePath => Path.Combine(ResolveDataDirectory(), "sitters.json");
    public static string BookingsFilePath => Path.Combine(ResolveDataDirectory(), "bookings.json");
    public static string MessagesFilePath => Path.Combine(ResolveDataDirectory(), "messages.json");

    public static string ResolveDataDirectory()
    {
        var currentDir = Directory.GetCurrentDirectory();
        if (File.Exists(Path.Combine(currentDir, "BlazorApp1.csproj")))
        {
            return currentDir;
        }

        var subDir = Path.Combine(currentDir, "BlazorApp1");
        if (Directory.Exists(subDir))
        {
            return subDir;
        }

        return currentDir;
    }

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

    public static void ReloadAllFromStorage()
    {
        lock (StoreLock)
        {
            _sitters = LoadSitters();
            _bookings = LoadBookings();
            _messages = LoadMessages();
        }
    }

    public static SitterProfile GetSitterById(int sitterId)
    {
        return Sitters.FirstOrDefault(s => s.Id == sitterId)
            ?? new SitterProfile
            {
                Id = sitterId,
                Name = "Assigned Sitter",
                Age = 25,
                Rating = 5.0,
                Location = "Pretoria",
                PhotoUrl = CreateAvatar("#0f766e", "#fde68a", "#1e293b", "NW")
            };
    }

    public static bool AreDatesAvailable(int sitterId, DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate) endDate = startDate;
        var sitter = Sitters.FirstOrDefault(s => s.Id == sitterId);
        if (sitter is null || !sitter.AvailableDates.Any()) return false;

        for (var d = startDate; d <= endDate; d = d.AddDays(1))
        {
            if (!sitter.AvailableDates.Contains(d))
            {
                return false;
            }
        }

        return true;
    }

    public static bool HasDateConflict(int sitterId, DateOnly startDate, DateOnly endDate)
    {
        if (endDate < startDate) endDate = startDate;
        return Bookings.Any(b =>
            !b.IsCompleted &&
            b.SitterId == sitterId &&
            startDate <= b.EndDate &&
            endDate >= b.StartDate);
    }

    public static List<DateOnly> GetOpenAvailableDates(int sitterId)
    {
        var sitter = GetSitterById(sitterId);
        return GetOpenAvailableDates(sitterId, sitter.AvailableDates);
    }

    public static List<DateOnly> GetOpenAvailableDates(SitterProfile sitter)
        => GetOpenAvailableDates(sitter.Id, sitter.AvailableDates);

    public static List<DateOnly> GetOpenAvailableDates(int sitterId, IEnumerable<DateOnly> availableDates)
    {
        var bookedDates = Bookings
            .Where(b => !b.IsCompleted && b.SitterId == sitterId)
            .SelectMany(b =>
            {
                var days = new List<DateOnly>();
                for (var d = b.StartDate; d <= b.EndDate; d = d.AddDays(1))
                {
                    days.Add(d);
                }
                return days;
            })
            .ToHashSet();

        return availableDates
            .Where(d => !bookedDates.Contains(d))
            .Distinct()
            .OrderBy(d => d)
            .ToList();
    }

    public static List<DateOnly> GetOpenAvailableDates(SitterProfile sitter, IEnumerable<DateOnly> availableDates)
        => GetOpenAvailableDates(sitter.Id, availableDates);

    public static List<DateOnly> GetOpenAvailableDates(int sitterId, DateOnly fromDate)
    {
        var sitter = GetSitterById(sitterId);
        return GetOpenAvailableDates(sitterId, sitter.AvailableDates)
            .Where(d => d >= fromDate)
            .ToList();
    }

    public static List<DateOnly> GetOpenAvailableDates(SitterProfile sitter, DateOnly fromDate)
        => GetOpenAvailableDates(sitter.Id, fromDate);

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

    public static string FormatOpenAvailableDates(SitterProfile sitter, IEnumerable<DateOnly> availableDates, bool includeYear = true, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, availableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: includeYear);
    }

    public static string FormatOpenAvailableDates(int sitterId, IEnumerable<DateOnly> availableDates, bool includeYear = true, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), availableDates, includeYear, fallbackText);

    public static string FormatOpenAvailableDates(SitterProfile sitter, string? fallbackText, bool includeYear)
        => FormatOpenAvailableDates(sitter, includeYear, fallbackText);

    public static string FormatOpenAvailableDates(int sitterId, string? fallbackText, bool includeYear)
        => FormatOpenAvailableDates(GetSitterById(sitterId), includeYear, fallbackText);

    public static string FormatOpenAvailableDates(int sitterId, IEnumerable<DateOnly> availableDates, string? fallbackText)
    {
        var openDates = GetOpenAvailableDates(sitterId, availableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: true);
    }

    public static string FormatOpenAvailableDates(SitterProfile sitter, int maxRanges, string fallbackText)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, sitter.AvailableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges, includeYear: true);
    }

    public static string FormatOpenAvailableDates(int sitterId, int maxRanges, string fallbackText)
        => FormatOpenAvailableDates(GetSitterById(sitterId), maxRanges, fallbackText);

    public static string FormatOpenAvailableDates(SitterProfile sitter, DateOnly fromDate, string fallbackText)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, fromDate);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: true);
    }

    public static string FormatOpenAvailableDates(int sitterId, DateOnly fromDate, string fallbackText)
        => FormatOpenAvailableDates(GetSitterById(sitterId), fromDate, fallbackText);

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

    public static SitterProfile EnsureSitterProfileForUser(UserAccount user)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();

            if (user.SitterProfileId is not null)
            {
                var byId = _sitters.FirstOrDefault(s => s.Id == user.SitterProfileId.Value);
                if (byId is not null) return byId;
            }

            var existingByName = _sitters.FirstOrDefault(s =>
                s.Name.Equals(user.FullName.Trim(), StringComparison.OrdinalIgnoreCase));

            if (existingByName is not null)
            {
                return existingByName;
            }

            var palette = new[]
            {
                ("#0f766e", "#fde68a", "#1e293b"),
                ("#1d4ed8", "#fed7aa", "#0f172a"),
                ("#b45309", "#fecdd3", "#1e293b"),
                ("#4338ca", "#bae6fd", "#0f172a"),
                ("#047857", "#fef08a", "#1e293b"),
                ("#9f1239", "#fde68a", "#0f172a")
            };
            var colors = palette[_sitters.Count % palette.Length];
            var area = string.IsNullOrWhiteSpace(user.Location) ? "Pretoria" : user.Location.Trim();

            var newProfile = new SitterProfile
            {
                Id = _sitters.Any() ? _sitters.Max(s => s.Id) + 1 : 1,
                Name = user.FullName.Trim(),
                Age = user.AppliedSitterAge > 0 ? user.AppliedSitterAge : 25,
                Rating = 5.0,
                ReviewCount = 0,
                SittingTypes = user.AppliedSittingTypes.Any()
                    ? new List<string>(user.AppliedSittingTypes)
                    : new() { "House Sitting", "Child Sitting", "Dog Sitting" },
                Location = area,
                Latitude = user.Latitude,
                Longitude = user.Longitude,
                AvailableDates = new List<DateOnly>(),
                Bio = !string.IsNullOrWhiteSpace(user.AppliedSitterBio)
                    ? user.AppliedSitterBio.Trim()
                    : $"Verified NestWatch sitter based in {area}.",
                PhotoUrl = CreateAvatar(colors.Item1, colors.Item2, colors.Item3, GetInitials(user.FullName))
            };

            _sitters.Add(newProfile);
            SaveSittersLocked();
            return newProfile;
        }
    }

    public static void UpdateSitterProfile(
        int sitterId,
        int age,
        string location,
        string bio,
        List<string> sittingTypes,
        double? latitude = null,
        double? longitude = null)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var profile = _sitters.FirstOrDefault(s => s.Id == sitterId);
            if (profile is null) return;

            profile.Age = Math.Clamp(age, 18, 85);
            profile.Location = string.IsNullOrWhiteSpace(location) ? profile.Location : location.Trim();
            if (latitude is not null && longitude is not null)
            {
                profile.Latitude = latitude;
                profile.Longitude = longitude;
            }
            profile.Bio = string.IsNullOrWhiteSpace(bio) ? profile.Bio : bio.Trim();
            profile.SittingTypes = sittingTypes.Any() ? sittingTypes : new() { "House Sitting" };
            SaveSittersLocked();
        }
    }

    public static void UpdateSitterProfile(int sitterId, int age, string location, string dateAvailable, string bio, List<string> sittingTypes)
        => UpdateSitterProfile(sitterId, age, location, bio, sittingTypes);

    public static void UpdateSitterAvailableDates(int sitterId, IEnumerable<DateOnly> dates)
    {
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var profile = _sitters.FirstOrDefault(s => s.Id == sitterId);
            if (profile is null) return;

            profile.AvailableDates = dates
                .Distinct()
                .OrderBy(d => d)
                .ToList();
            SaveSittersLocked();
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

    public static void RemoveSitterProfile(int? sitterId)
    {
        if (sitterId is null) return;
        lock (StoreLock)
        {
            _sitters ??= LoadSitters();
            var profile = _sitters.FirstOrDefault(s => s.Id == sitterId.Value);
            if (profile is not null)
            {
                _sitters.Remove(profile);
                SaveSittersLocked();
            }
        }
    }

    public static void SyncSittersWithUsers(IEnumerable<UserAccount> users)
    {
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

    public static void RequestSitter(
        SitterProfile sitter,
        string sittingType,
        string stayType,
        double distanceKm,
        DateOnly startDate,
        DateOnly endDate,
        string notes,
        UserAccount customer)
        => RequestSitter(sitter, sittingType, stayType, "Discussed between Sitter and Customer", distanceKm, startDate, endDate, notes, customer);

    public static void RequestSitter(
        SitterProfile sitter,
        string sittingType,
        string stayType,
        string foodOption,
        double distanceKm,
        DateOnly startDate,
        DateOnly endDate,
        string notes,
        UserAccount customer)
    {
        if (endDate < startDate)
        {
            endDate = startDate;
        }

        double cleanKm = Math.Max(0, distanceKm);
        var quote = NestWatchPricing.CalculateQuote(
            sittingType,
            stayType,
            foodOption,
            cleanKm,
            startDate,
            endDate);

        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            _bookings.Insert(0, new SittingBooking
            {
                Id = _bookings.Any() ? _bookings.Max(b => b.Id) + 1 : 101,
                SitterId = sitter.Id,
                CustomerEmail = customer.Email,
                CustomerName = customer.FullName,
                CustomerPhone = customer.PhoneNumber,
                CustomerLocation = customer.Location,
                SittingType = sittingType,
                StayType = stayType,
                FoodOption = string.IsNullOrWhiteSpace(foodOption) ? "Discussed between Sitter and Customer" : foodOption,
                DistanceKm = cleanKm,
                DistanceOption = cleanKm <= NestWatchPricing.FreeDistanceKm
                    ? $"{cleanKm:0.0} km (Included — first 10 km free)"
                    : $"{cleanKm:0.0} km (+R {quote.DistanceFee:N2} after 10 km)",
                TotalPrice = quote.TotalAmount,
                DepositAmount = quote.DepositAmount,
                AcceptedClientTerms = true,
                StartDate = startDate,
                EndDate = endDate,
                Notes = string.IsNullOrWhiteSpace(notes) ? "Standard sitting request." : notes.Trim(),
                IsCompleted = false
            });
            SaveBookingsLocked();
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

    public static void CancelBooking(int bookingId)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is not null && !booking.IsCompleted)
            {
                _bookings.Remove(booking);
                SaveBookingsLocked();
            }
        }
    }

    public static void RequestCancellation(int bookingId, string reason)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is not null && !booking.IsCompleted)
            {
                booking.CancellationRequested = true;
                booking.CancellationReason = string.IsNullOrWhiteSpace(reason)
                    ? "Client requested cancellation discussion."
                    : reason.Trim();
                booking.CancellationRequestedAt = DateTime.Now;
                SaveBookingsLocked();
            }
        }
    }

    public static void ResolveCancellation(int bookingId, bool approveRemoval)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is null) return;

            if (approveRemoval)
            {
                _bookings.Remove(booking);
            }
            else
            {
                booking.CancellationRequested = false;
                booking.CancellationReason = null;
                booking.CancellationRequestedAt = null;
            }
            SaveBookingsLocked();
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
                var sitter = _sitters.FirstOrDefault(s => s.Id == booking.SitterId);
                if (sitter is not null && booking.UserRating is null)
                {
                    double totalScore = (sitter.Rating * sitter.ReviewCount) + stars;
                    sitter.ReviewCount += 1;
                    sitter.Rating = Math.Round(totalScore / sitter.ReviewCount, 1);
                    SaveSittersLocked();
                }

                booking.UserRating = stars;
                booking.UserReview = string.IsNullOrWhiteSpace(review) ? null : review.Trim();
                SaveBookingsLocked();
            }
        }
    }

    public static List<ChatMessage> GetMessagesForBooking(int bookingId)
    {
        return Messages
            .Where(m => m.BookingId == bookingId)
            .OrderBy(m => m.SentAt)
            .ToList();
    }

    public static List<ChatMessage> GetMessagesForSitter(int sitterId)
    {
        return Messages
            .Where(m => m.SitterId == sitterId)
            .OrderBy(m => m.SentAt)
            .ToList();
    }

    public static (bool Success, string? Error) SendMessage(int bookingId, string senderName, string senderRole, string text)
    {
        var booking = Bookings.FirstOrDefault(b => b.Id == bookingId);
        if (booking is null) return (false, "Booking not found.");
        return SendMessage(bookingId, booking.SitterId, booking.CustomerEmail, senderName, senderRole, text);
    }

    public static (bool Success, string? Error) SendMessage(
        int bookingId,
        int sitterId,
        string customerEmail,
        string senderName,
        string senderRole,
        string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return (false, "Please type a message first.");
        }

        if (Regex.IsMatch(text, @"\d"))
        {
            return (false, "Numbers and digits are not allowed in messages for your safety.");
        }

        lock (StoreLock)
        {
            _messages ??= LoadMessages();
            _messages.Add(new ChatMessage
            {
                Id = _messages.Any() ? _messages.Max(m => m.Id) + 1 : 1,
                BookingId = bookingId,
                SitterId = sitterId,
                CustomerEmail = customerEmail,
                SenderName = senderName,
                SenderRole = senderRole,
                Text = text.Trim(),
                SentAt = DateTime.Now
            });
            SaveMessagesLocked();
            return (true, null);
        }
    }

    public static void DeleteMessage(int messageId)
    {
        lock (StoreLock)
        {
            _messages ??= LoadMessages();
            var msg = _messages.FirstOrDefault(m => m.Id == messageId);
            if (msg is not null)
            {
                _messages.Remove(msg);
                SaveMessagesLocked();
            }
        }
    }

    private static void SaveSittersLocked()
    {
        if (_sitters is null) return;
        var json = JsonSerializer.Serialize(_sitters, JsonOptions);
        CloudDb.SaveJson("sitters", json);
        try
        {
            File.WriteAllText(SittersFilePath, json);
        }
        catch { }
    }

    private static void SaveBookingsLocked()
    {
        if (_bookings is null) return;
        var json = JsonSerializer.Serialize(_bookings, JsonOptions);
        CloudDb.SaveJson("bookings", json);
        try
        {
            File.WriteAllText(BookingsFilePath, json);
        }
        catch { }
    }

    private static void SaveMessagesLocked()
    {
        if (_messages is null) return;
        var json = JsonSerializer.Serialize(_messages, JsonOptions);
        CloudDb.SaveJson("messages", json);
        try
        {
            File.WriteAllText(MessagesFilePath, json);
        }
        catch { }
    }

    private static List<SitterProfile> LoadSitters()
    {
        var cloudJson = CloudDb.LoadJson("sitters");
        if (!string.IsNullOrWhiteSpace(cloudJson))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<List<SitterProfile>>(cloudJson, JsonOptions);
                if (loaded is not null) return loaded;
            }
            catch { }
        }

        if (!CloudDb.IsConfigured)
        {
            try
            {
                if (File.Exists(SittersFilePath))
                {
                    var loaded = JsonSerializer.Deserialize<List<SitterProfile>>(File.ReadAllText(SittersFilePath), JsonOptions);
                    if (loaded is not null) return loaded;
                }
            }
            catch { }
        }

        _sitters = new List<SitterProfile>();
        SaveSittersLocked();
        return _sitters;
    }

    private static List<SittingBooking> LoadBookings()
    {
        var cloudJson = CloudDb.LoadJson("bookings");
        if (!string.IsNullOrWhiteSpace(cloudJson))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<List<SittingBooking>>(cloudJson, JsonOptions);
                if (loaded is not null) return loaded;
            }
            catch { }
        }

        if (!CloudDb.IsConfigured)
        {
            try
            {
                if (File.Exists(BookingsFilePath))
                {
                    var loaded = JsonSerializer.Deserialize<List<SittingBooking>>(File.ReadAllText(BookingsFilePath), JsonOptions);
                    if (loaded is not null) return loaded;
                }
            }
            catch { }
        }

        _bookings = new List<SittingBooking>();
        SaveBookingsLocked();
        return _bookings;
    }

    private static List<ChatMessage> LoadMessages()
    {
        var cloudJson = CloudDb.LoadJson("messages");
        if (!string.IsNullOrWhiteSpace(cloudJson))
        {
            try
            {
                var loaded = JsonSerializer.Deserialize<List<ChatMessage>>(cloudJson, JsonOptions);
                if (loaded is not null) return loaded;
            }
            catch { }
        }

        if (!CloudDb.IsConfigured)
        {
            try
            {
                if (File.Exists(MessagesFilePath))
                {
                    var loaded = JsonSerializer.Deserialize<List<ChatMessage>>(File.ReadAllText(MessagesFilePath), JsonOptions);
                    if (loaded is not null) return loaded;
                }
            }
            catch { }
        }

        _messages = new List<ChatMessage>();
        SaveMessagesLocked();
        return _messages;
    }

    private static string GetInitials(string fullName)
    {
        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0) return "NW";
        if (parts.Length == 1) return parts[0][..Math.Min(2, parts[0].Length)].ToUpperInvariant();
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