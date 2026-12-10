using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Aggregates;

/// <summary>
/// PDD — Point De Distribution: a place where a Soul In Need can receive help
/// (food bank, soup kitchen, solidarity fridge, shelter…). Managed by an INT.
/// </summary>
public sealed class DistributionPoint : AggregateRoot
{
    public const int NameMaxLength = 150;
    public const int AddressMaxLength = 300;
    public const int TextMaxLength = 1000;
    public const int ContactMaxLength = 200;

    private List<HelpCategory> _categories = [];

    // Required by EF Core
    private DistributionPoint()
    {
    }

    public string Name { get; private set; } = null!;
    public DistributionPointType Type { get; private set; }
    public string Address { get; private set; } = null!;
    public GpsCoordinate Position { get; private set; } = null!;
    public string? OpeningHours { get; private set; }
    public string? Contact { get; private set; }
    public string? Description { get; private set; }
    public IReadOnlyCollection<HelpCategory> Categories => _categories.AsReadOnly();
    public SensitiveSoul Manager { get; private set; } = null!;
    public bool IsActive { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    public static DistributionPoint Create(SensitiveSoul manager, DistributionPointDetails details, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(manager);

        var point = new DistributionPoint
        {
            Manager = manager,
            IsActive = true,
            CreatedAt = now,
        };
        point.Apply(details, now);
        return point;
    }

    public void Update(SensitiveSoul actor, bool isAdmin, DistributionPointDetails details, DateTimeOffset now)
    {
        EnsureManager(actor, isAdmin);
        Apply(details, now);
    }

    public void SetActive(SensitiveSoul actor, bool isAdmin, bool active, DateTimeOffset now)
    {
        EnsureManager(actor, isAdmin);
        IsActive = active;
        UpdatedAt = now;
    }

    public bool IsManagedBy(string userId) => Manager.Is(userId);

    private void Apply(DistributionPointDetails details, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentNullException.ThrowIfNull(details.Position);

        Name = Required(details.Name, NameMaxLength, "distribution-point.name");
        Address = Required(details.Address, AddressMaxLength, "distribution-point.address");
        Type = details.Type;
        Position = details.Position;
        OpeningHours = Optional(details.OpeningHours, TextMaxLength, "distribution-point.opening-hours");
        Contact = Optional(details.Contact, ContactMaxLength, "distribution-point.contact");
        Description = Optional(details.Description, TextMaxLength, "distribution-point.description");

        var categories = details.Categories.Distinct().ToList();
        if (categories.Count == 0)
            throw new DomainException("distribution-point.categories-required", "A distribution point must distribute at least one category of help.");
        _categories = categories;

        UpdatedAt = now;
    }

    private void EnsureManager(SensitiveSoul actor, bool isAdmin)
    {
        if (!isAdmin && !Manager.Is(actor.Id))
            throw new DomainForbiddenException("distribution-point.not-manager", "Only the manager of the distribution point can do this.");
    }

    private static string Required(string? value, int maxLength, string code)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException($"{code}-required", $"{code} is required.");
        return Optional(value, maxLength, code)!;
    }

    private static string? Optional(string? value, int maxLength, string code)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var trimmed = value.Trim();
        if (trimmed.Length > maxLength)
            throw new DomainException($"{code}-too-long", $"{code} cannot exceed {maxLength} characters.");
        return trimmed;
    }
}

public sealed record DistributionPointDetails(
    string Name,
    DistributionPointType Type,
    string Address,
    GpsCoordinate Position,
    IEnumerable<HelpCategory> Categories,
    string? OpeningHours,
    string? Contact,
    string? Description);
