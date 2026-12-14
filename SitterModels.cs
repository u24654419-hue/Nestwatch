using System.Text.Json;
using System.Text.Json.Serialization;

namespace NestWatch.Models;

public static class NestWatchPricing
{
    // Adjust any of these rates anytime as your business pricing evolves
    public const decimal DepositPercentage = 0.20m; // 20% deposit
    public const double FreeDistanceKm = 10.0; // First 10 km are free (no additional pay)
    public const decimal PricePerKmAfterFree = 3.50m; // R 3.50 per km after the first 10 km

    // Daily base rates (per day)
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

    // First 10 km are included at R 0.00; every km after 10 km is R 3.50/km
    public static double GetChargeableKm(double totalDistanceKm)
    {
        double cleanKm = Math.Max(0, totalDistanceKm);
        return Math.Max(0, Math.Round(cleanKm - FreeDistanceKm, 1));
    }

    public static decimal GetDistanceFee(double totalDistanceKm)
    {
        double chargeableKm = GetChargeableKm(totalDistanceKm);
        return Math.Round((decimal)chargeableKm * PricePerKmAfterFree, 2);
    }

    public static BookingQuote CalculateQuote(
        string sittingType,
        string stayType,
        double totalDistanceKm,
        DateOnly startDate,
        DateOnly endDate)
    {
        if (endDate < startDate) endDate = startDate;
        int days = (endDate.DayNumber - startDate.DayNumber) + 1;

        decimal dailyStayRate = GetBaseDailyRate(sittingType, stayType);
        decimal staySubtotal = dailyStayRate * days;

        double cleanKm = Math.Max(0, Math.Round(totalDistanceKm, 1));
        double chargeableKm = GetChargeableKm(cleanKm);
        decimal distanceFee = GetDistanceFee(cleanKm);

        decimal total = staySubtotal + distanceFee;
        decimal deposit = Math.Round(total * DepositPercentage, 2);
        decimal balanceDue = total - deposit;

        return new BookingQuote
        {
            Days = days,
            DailyStayRate = dailyStayRate,
            StaySubtotal = staySubtotal,
            TotalDistanceKm = cleanKm,
            FreeDistanceKm = FreeDistanceKm,
            ChargeableDistanceKm = chargeableKm,
            PricePerKm = PricePerKmAfterFree,
            DistanceFee = distanceFee,
            TotalAmount = total,
            DepositAmount = deposit,
            BalanceDue = balanceDue
        };
    }
}

public class BookingQuote
{
    public int Days { get; set; }
    public decimal DailyStayRate { get; set; }
    public decimal StaySubtotal { get; set; }
    public double TotalDistanceKm { get; set; }
    public double FreeDistanceKm { get; set; }
    public double ChargeableDistanceKm { get; set; }
    public decimal PricePerKm { get; set; }
    public decimal DistanceFee { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal DepositAmount { get; set; }
    public decimal BalanceDue { get; set; }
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
    public string DateAvailable => NestWatchStore.FormatOpenAvailableDates(
        Id,
        DateOnly.FromDateTime(DateTime.Today),
        includeYear: true,
        fallbackText: "No dates selected yet");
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
    public string FoodOption { get; set; } = "Discussed between Sitter & Customer";
    public double DistanceKm { get; set; }
    public string DistanceOption { get; set; } = "0 km (First 10 km free)";
    public decimal TotalPrice { get; set; }
    public decimal DepositAmount { get; set; }
    public bool AcceptedClientTerms { get; set; }
    public DateOnly StartDate { get; set; } = DateOnly.FromDateTime(DateTime.Today);
    public DateOnly EndDate { get; set; } = DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    // Cancellation sent to Admin for discussion
    public bool CancellationRequested { get; set; }
    public string CancellationReason { get; set; } = string.Empty;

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
}

public class SittingMessage
{
    public int Id { get; set; }
    public int BookingId { get; set; }
    public string SenderRole { get; set; } = "Customer"; // "Customer" or "Sitter"
    public string SenderName { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime SentAt { get; set; } = DateTime.Now;

    [JsonIgnore]
    public string Text
    {
        get => Content;
        set => Content = value;
    }
}

public class ChatMessage : SittingMessage
{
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
    private static List<SittingMessage>? _messages;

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

    public static List<SittingMessage> Messages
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

    public static List<SittingMessage> GetMessagesForBooking(int bookingId)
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

    public static string? SendBookingMessage(int bookingId, string senderRole, string senderName, string content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return "Please type a message before sending.";
        }

        // Enforce "no numbers" rule so contact numbers cannot be shared in chat
        if (content.Any(char.IsDigit))
        {
            return "Numbers are not allowed in messages. Please write your message without digits or phone numbers.";
        }

        lock (StoreLock)
        {
            _messages ??= LoadMessages();
            _messages.Add(new SittingMessage
            {
                Id = _messages.Any() ? _messages.Max(m => m.Id) + 1 : 1,
                BookingId = bookingId,
                SenderRole = senderRole,
                SenderName = senderName.Trim(),
                Content = content.Trim(),
                SentAt = DateTime.Now
            });
            SaveMessagesLocked();
        }

        return null;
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

    public static List<DateOnly> GetOpenAvailableDates(int sitterId)
    {
        var sitter = GetSitterById(sitterId);
        return GetOpenAvailableDates(sitterId, sitter.AvailableDates);
    }

    public static List<DateOnly> GetOpenAvailableDates(SitterProfile sitter)
        => GetOpenAvailableDates(sitter.Id, sitter.AvailableDates);

    public static List<DateOnly> GetOpenAvailableDates(int sitterId, DateOnly fromDate)
    {
        var sitter = GetSitterById(sitterId);
        return GetOpenAvailableDates(sitterId, sitter.AvailableDates)
            .Where(d => d >= fromDate)
            .ToList();
    }

    public static List<DateOnly> GetOpenAvailableDates(SitterProfile sitter, DateOnly fromDate)
        => GetOpenAvailableDates(sitter.Id, fromDate);

    // Overloads accepting (sitterId / SitterProfile, DateOnly fromDate, bool includeYear, ...)
    public static string FormatOpenAvailableDates(int sitterId, DateOnly fromDate, bool includeYear, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitterId, fromDate);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: includeYear);
    }

    public static string FormatOpenAvailableDates(SitterProfile sitter, DateOnly fromDate, bool includeYear, string? fallbackText = null)
        => FormatOpenAvailableDates(sitter.Id, fromDate, includeYear, fallbackText);

    // Overloads accepting (sitterId / SitterProfile, DateOnly fromDate, string? fallbackText = null)
    public static string FormatOpenAvailableDates(int sitterId, DateOnly fromDate, string? fallbackText = null)
        => FormatOpenAvailableDates(sitterId, fromDate, includeYear: true, fallbackText);

    public static string FormatOpenAvailableDates(SitterProfile sitter, DateOnly fromDate, string? fallbackText = null)
        => FormatOpenAvailableDates(sitter.Id, fromDate, includeYear: true, fallbackText);

    // Overloads accepting (sitterId / SitterProfile, bool includeYear, string? fallbackText = null)
    public static string FormatOpenAvailableDates(SitterProfile sitter, bool includeYear, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, sitter.AvailableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: includeYear);
    }

    public static string FormatOpenAvailableDates(int sitterId, bool includeYear, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), includeYear, fallbackText);

    // Overloads accepting (sitterId / SitterProfile, int maxRanges, bool includeYear, string? fallbackText = null)
    public static string FormatOpenAvailableDates(SitterProfile sitter, int maxRanges, bool includeYear, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, sitter.AvailableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges, includeYear);
    }

    public static string FormatOpenAvailableDates(int sitterId, int maxRanges, bool includeYear, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), maxRanges, includeYear, fallbackText);

    // Overloads accepting (sitterId / SitterProfile, int maxRanges, string fallbackText)
    public static string FormatOpenAvailableDates(SitterProfile sitter, int maxRanges, string fallbackText)
        => FormatOpenAvailableDates(sitter, maxRanges, includeYear: true, fallbackText);

    public static string FormatOpenAvailableDates(int sitterId, int maxRanges, string fallbackText)
        => FormatOpenAvailableDates(GetSitterById(sitterId), maxRanges, includeYear: true, fallbackText);

    // Overloads accepting (sitterId / SitterProfile, IEnumerable<DateOnly>, ...)
    public static string FormatOpenAvailableDates(SitterProfile sitter, IEnumerable<DateOnly> availableDates, bool includeYear, string? fallbackText = null)
    {
        var openDates = GetOpenAvailableDates(sitter.Id, availableDates);
        if (openDates.Count == 0)
            return string.IsNullOrWhiteSpace(fallbackText) ? "No open dates available" : fallbackText;

        return FormatDateRanges(openDates, maxRanges: null, includeYear: includeYear);
    }

    public static string FormatOpenAvailableDates(int sitterId, IEnumerable<DateOnly> availableDates, bool includeYear, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), availableDates, includeYear, fallbackText);

    public static string FormatOpenAvailableDates(int sitterId, IEnumerable<DateOnly> availableDates, string? fallbackText = null)
        => FormatOpenAvailableDates(GetSitterById(sitterId), availableDates, includeYear: true, fallbackText);

    // Overloads accepting (sitterId / SitterProfile, string? fallbackText, bool includeYear)
    public static string FormatOpenAvailableDates(SitterProfile sitter, string? fallbackText, bool includeYear)
        => FormatOpenAvailableDates(sitter, includeYear, fallbackText);

    public static string FormatOpenAvailableDates(int sitterId, string? fallbackText, bool includeYear)
        => FormatOpenAvailableDates(GetSitterById(sitterId), includeYear, fallbackText);

    // 1-argument overloads
    public static string FormatOpenAvailableDates(int sitterId)
        => FormatOpenAvailableDates(GetSitterById(sitterId), includeYear: true);

    public static string FormatOpenAvailableDates(SitterProfile sitter)
        => FormatOpenAvailableDates(sitter, includeYear: true);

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
    {
        if (endDate < startDate)
        {
            endDate = startDate;
        }

        double cleanKm = Math.Max(0, Math.Round(distanceKm, 1));
        var quote = NestWatchPricing.CalculateQuote(
            sittingType,
            stayType,
            cleanKm,
            startDate,
            endDate);

        string distLabel = cleanKm <= NestWatchPricing.FreeDistanceKm
            ? $"{cleanKm:0.#} km (Within 10 km free radius)"
            : $"{cleanKm:0.#} km ({quote.ChargeableDistanceKm:0.#} km chargeable @ R {NestWatchPricing.PricePerKmAfterFree:0.00}/km)";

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
                FoodOption = "Discussed between Sitter & Customer",
                DistanceKm = cleanKm,
                DistanceOption = distLabel,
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

    public static void RequestCancellation(int bookingId, string? reason)
    {
        lock (StoreLock)
        {
            _bookings ??= LoadBookings();
            var booking = _bookings.FirstOrDefault(b => b.Id == bookingId);
            if (booking is not null && !booking.IsCompleted)
            {
                booking.CancellationRequested = true;
                booking.CancellationReason = string.IsNullOrWhiteSpace(reason)
                    ? "Client requested cancellation discussion with Admin."
                    : reason.Trim();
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
                booking.CancellationReason = string.Empty;
            }

            SaveBookingsLocked();
        }
    }

    public static void CancelBooking(int bookingId)
    {
        ResolveCancellation(bookingId, approveRemoval: true);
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
                booking.CancellationRequested = false;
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

    private static void SaveSittersLocked()
    {
        try
        {
            if (_sitters is null) return;
            File.WriteAllText(SittersFilePath, JsonSerializer.Serialize(_sitters, JsonOptions));
        }
        catch { }
    }

    private static void SaveBookingsLocked()
    {
        try
        {
            if (_bookings is null) return;
            File.WriteAllText(BookingsFilePath, JsonSerializer.Serialize(_bookings, JsonOptions));
        }
        catch { }
    }

    private static void SaveMessagesLocked()
    {
        try
        {
            if (_messages is null) return;
            File.WriteAllText(MessagesFilePath, JsonSerializer.Serialize(_messages, JsonOptions));
        }
        catch { }
    }

    private static List<SitterProfile> LoadSitters()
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

        _sitters = new List<SitterProfile>();
        SaveSittersLocked();
        return _sitters;
    }

    private static List<SittingBooking> LoadBookings()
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

        _bookings = new List<SittingBooking>();
        SaveBookingsLocked();
        return _bookings;
    }

    private static List<SittingMessage> LoadMessages()
    {
        try
        {
            if (File.Exists(MessagesFilePath))
            {
                var loaded = JsonSerializer.Deserialize<List<SittingMessage>>(File.ReadAllText(MessagesFilePath), JsonOptions);
                if (loaded is not null) return loaded;
            }
        }
        catch { }

        _messages = new List<SittingMessage>();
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