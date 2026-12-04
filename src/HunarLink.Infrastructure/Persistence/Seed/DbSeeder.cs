using HunarLink.Application.Common.Interfaces;
using HunarLink.Domain.Entities;
using HunarLink.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace HunarLink.Infrastructure.Persistence.Seed;

/// <summary>
/// Seeds predefined Categories/Locations (per SRS 10.2: "Skill categories and
/// locations are pre-defined by the administrator"), demo accounts (one per
/// role), and a set of demo requests/bids/transactions/ratings/activity so the
/// Login, Dashboard and Explore screens are all testable end-to-end. Every
/// step is guarded by an existence check, so it's safe to run on every
/// startup. Passwords/OTPs are printed to the log only; never hardcode them in
/// the frontend.
/// </summary>
public class DbSeeder
{
    private const string DemoPassword = "Passw0rd!";

    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;
    private readonly ILogger<DbSeeder> _logger;

    public DbSeeder(ApplicationDbContext dbContext, IPasswordHasher passwordHasher, ILogger<DbSeeder> logger)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
        _logger = logger;
    }

    public async Task SeedAsync()
    {
        // Apply any pending migrations first so a fresh database comes up ready.
        // No-op once the schema is current, so it's safe on every startup.
        await _dbContext.Database.MigrateAsync();

        await SeedLocationsAsync();
        await SeedCategoriesAsync();
        await SeedDemoWorldAsync();
    }

    /// <summary>Predefined service areas (area name is unique across cities).</summary>
    private static readonly (string Area, string City)[] PredefinedLocations =
    {
        ("Gulberg", "Lahore"),
        ("Model Town", "Lahore"),
        ("DHA", "Lahore"),
        ("F-10", "Islamabad"),
        ("Gulshan-e-Iqbal", "Karachi"),
        ("Clifton", "Karachi"),
        ("PECHS", "Karachi"),
        ("Bahadurabad", "Karachi"),
        ("Gulistan-e-Jauhar", "Karachi"),
        ("North Nazimabad", "Karachi"),
        ("Nazimabad", "Karachi"),
        ("Federal B. Area", "Karachi"),
        ("Saddar", "Karachi"),
        ("Korangi", "Karachi"),
        ("Malir", "Karachi"),
    };

    /// <summary>Predefined skill categories: digital services and physical trades.</summary>
    private static readonly string[] PredefinedCategories =
    {
        "Home Repair",
        "Plumbing",
        "Electrician",
        "Carpentry",
        "AC & Appliance Repair",
        "Painting",
        "Cleaning",
        "Delivery",
        "Tailoring",
        "Cooking & Catering",
        "Beauty & Salon",
        "Car & Bike Repair",
        "Tutoring",
        "Design",
        "IT & Tech Support",
    };

    // Both lists are additive: anything missing is inserted, nothing existing is
    // renamed or removed, so an existing database picks up new entries on the
    // next startup without touching requests or skills that reference old ones.
    private async Task SeedLocationsAsync()
    {
        var existing = await _dbContext.Locations.Select(l => l.AreaName).ToListAsync();
        var have = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

        var missing = PredefinedLocations
            .Where(l => !have.Contains(l.Area))
            .Select(l => new Location { AreaName = l.Area, City = l.City })
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        _dbContext.Locations.AddRange(missing);
        await _dbContext.SaveChangesAsync();
    }

    private async Task SeedCategoriesAsync()
    {
        var existing = await _dbContext.Categories.Select(c => c.Name).ToListAsync();
        var have = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);

        var missing = PredefinedCategories
            .Where(name => !have.Contains(name))
            .Select(name => new Category { Name = name })
            .ToList();
        if (missing.Count == 0)
        {
            return;
        }

        _dbContext.Categories.AddRange(missing);
        await _dbContext.SaveChangesAsync();
    }

    /// <summary>
    /// Seeds demo users + wallets and a small graph of requests, bids,
    /// transactions, ratings and activity. Guarded by "any users exist" so the
    /// whole block runs exactly once.
    /// </summary>
    private async Task SeedDemoWorldAsync()
    {
        if (await _dbContext.Users.AnyAsync())
        {
            return;
        }

        var locations = await _dbContext.Locations.ToDictionaryAsync(l => l.AreaName, l => l);
        var categories = await _dbContext.Categories.ToDictionaryAsync(c => c.Name, c => c);

        // ---------- Users + wallets ----------
        var ayesha = CreateUser("Ayesha Khan", "ayesha@example.com", "03000000001", UserRole.Member, locations["Gulberg"].Id);
        var bilal = CreateUser("Bilal Raza", "bilal@example.com", "03000000002", UserRole.Member, locations["Gulberg"].Id);
        var hina = CreateUser("Hina Tariq", "hina@example.com", "03000000004", UserRole.Member, locations["Model Town"].Id);
        var admin = CreateUser("Admin User", "admin@hunarlink.app", "03000000003", UserRole.Admin, null);

        _dbContext.Users.AddRange(ayesha, bilal, hina, admin);
        await _dbContext.SaveChangesAsync();

        _dbContext.Wallets.AddRange(
            new Wallet { UserId = ayesha.Id, Balance = 240m },
            new Wallet { UserId = bilal.Id, Balance = 310m },
            new Wallet { UserId = hina.Id, Balance = 180m },
            new Wallet { UserId = admin.Id, Balance = 0m });
        await _dbContext.SaveChangesAsync();

        // ---------- Service requests ----------
        var tap = CreateRequest(ayesha, categories["Home Repair"], locations["Gulberg"],
            "Fix leaking tap — Kitchen",
            "Kitchen tap has been dripping for a week. Needs a plumber with their own tools, ideally this weekend.",
            50m, ServiceRequestStatus.InProgress);

        var tutoring = CreateRequest(ayesha, categories["Tutoring"], locations["Gulberg"],
            "Math tutoring, 2 sessions",
            "Need help preparing for a mid-term — weekends preferred.",
            60m, ServiceRequestStatus.Open);

        var logo = CreateRequest(ayesha, categories["Design"], locations["Gulberg"],
            "Logo design for shop",
            "Small grocery store — simple mark plus a signage file.",
            120m, ServiceRequestStatus.Open);

        var ac = CreateRequest(hina, categories["Home Repair"], locations["Model Town"],
            "AC servicing",
            "Split unit needs a gas refill and filter clean.",
            90m, ServiceRequestStatus.Open);

        var cleaning = CreateRequest(hina, categories["Cleaning"], locations["Model Town"],
            "Weekly house cleaning",
            "Looking for a reliable cleaner for a 3-bedroom house, once a week.",
            70m, ServiceRequestStatus.Open);

        var website = CreateRequest(hina, categories["IT & Tech Support"], locations["Gulberg"],
            "Website bug fixes",
            "A few layout bugs on a small business site built with WordPress.",
            100m, ServiceRequestStatus.Open);

        var heater = CreateRequest(ayesha, categories["Home Repair"], locations["Gulberg"],
            "Water heater install",
            "Replace an old geyser with a new 15L unit, already purchased.",
            75m, ServiceRequestStatus.Completed);

        _dbContext.ServiceRequests.AddRange(tap, tutoring, logo, ac, cleaning, website, heater);
        await _dbContext.SaveChangesAsync();

        // ---------- Bids ----------
        var bilalOnTap = CreateBid(tap, bilal, 42m, "Available today, bring my own tools. Can also check the pipe joint underneath.", BidStatus.Accepted);
        var bilalOnHeater = CreateBid(heater, bilal, 75m, "Done this exact model before, same day install.", BidStatus.Accepted);
        _dbContext.Bids.AddRange(
            bilalOnTap,
            CreateBid(tap, hina, 48m, "Can come by Sunday morning.", BidStatus.Rejected),
            CreateBid(tutoring, bilal, 55m, "5 years of O-level maths tutoring experience.", BidStatus.Submitted),
            CreateBid(tutoring, hina, 50m, "Weekends work for me.", BidStatus.Submitted),
            CreateBid(ac, bilal, 85m, "Gas refill + full filter clean, same day.", BidStatus.Submitted),
            bilalOnHeater);
        await _dbContext.SaveChangesAsync();

        // The tap job is In progress, so it has an assigned provider; the water
        // heater job is already Completed, also assigned to Bilal (My Jobs'
        // "Completed" tab and the Provider Profile "Jobs" stat need at least
        // one finished job to show real data).
        tap.AssignedBidId = bilalOnTap.Id;
        heater.AssignedBidId = bilalOnHeater.Id;
        await _dbContext.SaveChangesAsync();

        // ---------- Skills (FR-2, Provider Profile "Skills" chips) ----------
        _dbContext.SkillProfiles.AddRange(
            new SkillProfile { UserId = bilal.Id, CategoryId = categories["Home Repair"].Id, Description = "Plumbing" },
            new SkillProfile { UserId = bilal.Id, CategoryId = categories["Home Repair"].Id, Description = "Electrical" },
            new SkillProfile { UserId = bilal.Id, CategoryId = categories["Home Repair"].Id, Description = "Appliance Repair" },
            // Ayesha both requests and provides (wireframe w-profile): having a
            // skill profile is what lets her bid on other people's requests.
            new SkillProfile { UserId = ayesha.Id, CategoryId = categories["Tutoring"].Id, Description = "Mathematics: O-level and matric, weekends" },
            new SkillProfile { UserId = ayesha.Id, CategoryId = categories["Design"].Id, Description = "Graphic Design: logos, posters, social media" });
        await _dbContext.SaveChangesAsync();

        // ---------- Credit transactions (Ayesha's wallet history → trend) ----------
        var ayeshaWalletId = await _dbContext.Wallets.Where(w => w.UserId == ayesha.Id).Select(w => w.Id).FirstAsync();
        var now = DateTime.UtcNow;
        _dbContext.CreditTransactions.AddRange(
            new CreditTransaction { WalletId = ayeshaWalletId, Type = CreditTransactionType.AdminAdjustment, Amount = 200m, TimestampUtc = now.AddDays(-20), Description = "Welcome credits" },
            new CreditTransaction { WalletId = ayeshaWalletId, Type = CreditTransactionType.Spend, Amount = 60m, RelatedServiceRequestId = tutoring.Id, TimestampUtc = now.AddDays(-6), Description = "Math tutoring" },
            new CreditTransaction { WalletId = ayeshaWalletId, Type = CreditTransactionType.TransferOut, Amount = 20m, TimestampUtc = now.AddDays(-4), Description = "Transfer to Hina T." },
            new CreditTransaction { WalletId = ayeshaWalletId, Type = CreditTransactionType.AdminAdjustment, Amount = 120m, TimestampUtc = now.AddDays(-1), Description = "Top-up" });
        await _dbContext.SaveChangesAsync();

        // ---------- Ratings received by Ayesha (dashboard rating stat) ----------
        _dbContext.Ratings.AddRange(
            new Rating { ServiceRequestId = tap.Id, RaterId = bilal.Id, RateeId = ayesha.Id, Score = 5, Comment = "Clear brief, quick to confirm." },
            new Rating { ServiceRequestId = tutoring.Id, RaterId = hina.Id, RateeId = ayesha.Id, Score = 4, Comment = "Smooth to work with." });
        await _dbContext.SaveChangesAsync();

        // ---------- Ratings received by Bilal (Provider Profile reviews list) ----------
        _dbContext.Ratings.AddRange(
            new Rating { ServiceRequestId = heater.Id, RaterId = ayesha.Id, RateeId = bilal.Id, Score = 5, Comment = "Fixed our heater same day, very professional." });
        await _dbContext.SaveChangesAsync();

        // ---------- Activity feed (Ayesha) ----------
        _dbContext.ActivityLogs.AddRange(
            new ActivityLog { UserId = ayesha.Id, Action = "New bid received", Details = "Bilal R. bid 42 credits on \"Fix leaking tap — Kitchen\"", TimestampUtc = now.AddMinutes(-2) },
            new ActivityLog { UserId = ayesha.Id, Action = "Job in progress", Details = "\"Fix leaking tap — Kitchen\" was assigned to Bilal R.", TimestampUtc = now.AddHours(-1) },
            new ActivityLog { UserId = ayesha.Id, Action = "Credits topped up", Details = "120 credits added — balance now 240", TimestampUtc = now.AddDays(-1) });
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation(
            "Seeded demo world (password for all accounts: {Password}) — " +
            "Requester: {Requester} | Provider: {Provider} | Requester: {Requester2} | Admin: {Admin}",
            DemoPassword, ayesha.Email, bilal.Email, hina.Email, admin.Email);
    }

    private User CreateUser(string fullName, string email, string phone, UserRole role, Guid? defaultLocationId) => new()
    {
        FullName = fullName,
        Email = email,
        Phone = phone,
        Role = role,
        IsEmailVerified = true,
        IsActive = true,
        DefaultLocationId = defaultLocationId,
        PasswordHash = _passwordHasher.Hash(DemoPassword)
    };

    private static ServiceRequest CreateRequest(
        User requester, Category category, Location location,
        string title, string description, decimal creditBudget, ServiceRequestStatus status) => new()
    {
        RequesterId = requester.Id,
        CategoryId = category.Id,
        LocationId = location.Id,
        Title = title,
        Description = description,
        CreditBudget = creditBudget,
        Status = status
    };

    private static Bid CreateBid(ServiceRequest request, User provider, decimal amount, string message, BidStatus status) => new()
    {
        ServiceRequestId = request.Id,
        ProviderId = provider.Id,
        CreditAmount = amount,
        Message = message,
        Status = status
    };
}
