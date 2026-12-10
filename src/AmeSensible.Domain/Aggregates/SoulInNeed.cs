using AmeSensible.Domain.Entities;
using AmeSensible.Domain.Exceptions;
using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Aggregates;

/// <summary>
/// AB — Âme dans le Besoin. An AB has no account: it is reported by a Sensitive Soul.
/// <para>
/// Privacy rules: the exact position is only visible to the reporter and to the Sensitive Souls
/// taking charge of one of its needs. Everybody else only sees a blurred position (~100 m).
/// After <see cref="InactivityPeriod"/> without activity, the report expires and its exact position is erased.
/// </para>
/// </summary>
public sealed class SoulInNeed : AggregateRoot
{
    /// <summary>Two reports closer than this distance are probably the same AB.</summary>
    public const int DuplicateDetectionRadiusInMeters = 10;

    public const int DescriptionMaxLength = 280;

    /// <summary>A report without activity (confirmation, new need, taking charge…) during this period expires.</summary>
    public static readonly TimeSpan InactivityPeriod = TimeSpan.FromDays(30);

    private readonly List<Need> _needs = [];

    // Required by EF Core
    private SoulInNeed()
    {
    }

    private SoulInNeed(GpsCoordinate position, string? description, SensitiveSoul reportedBy, DateTimeOffset now)
    {
        ExactPosition = position;
        PublicPosition = position.Blur();
        Description = NormalizeDescription(description);
        ReportedBy = reportedBy;
        ReportedAt = now;
        LastActivityAt = now;
        Status = SoulInNeedStatus.Active;
    }

    public GpsCoordinate ExactPosition { get; private set; } = null!;
    public GpsCoordinate PublicPosition { get; private set; } = null!;

    /// <summary>Short anonymous description helping to recognise the AB (never a name).</summary>
    public string? Description { get; private set; }

    public SensitiveSoul ReportedBy { get; private set; } = null!;
    public DateTimeOffset ReportedAt { get; private set; }
    public DateTimeOffset LastActivityAt { get; private set; }
    public SoulInNeedStatus Status { get; private set; }

    public IReadOnlyCollection<Need> Needs => _needs.AsReadOnly();

    public bool IsActive => Status == SoulInNeedStatus.Active;

    public static SoulInNeed Report(
        GpsCoordinate position,
        string? description,
        SensitiveSoul reportedBy,
        IEnumerable<(HelpCategory Category, string? Description)> needs,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(position);
        ArgumentNullException.ThrowIfNull(reportedBy);

        var soulInNeed = new SoulInNeed(position, description, reportedBy, now);
        foreach (var (category, needDescription) in needs)
            soulInNeed._needs.Add(new Need(category, needDescription, now));

        return soulInNeed;
    }

    public Need AddNeed(HelpCategory category, string? description, DateTimeOffset now)
    {
        EnsureActive();

        var normalized = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        if (_needs.Any(n => n.IsPending && n.Category == category
                            && string.Equals(n.Description, normalized, StringComparison.OrdinalIgnoreCase)))
            throw new DomainException("need.duplicate", "This need is already reported.");

        var need = new Need(category, description, now);
        _needs.Add(need);
        Touch(now);
        return need;
    }

    /// <summary>A Sensitive Soul confirms the AB is still there.</summary>
    public void ConfirmPresence(DateTimeOffset now)
    {
        EnsureActive();
        Touch(now);
    }

    public void TakeChargeOfNeed(long needId, SensitiveSoul helper, DateTimeOffset now)
    {
        EnsureActive();
        GetNeed(needId).TakeCharge(helper, now);
        Touch(now);
    }

    public void ReleaseNeed(long needId, SensitiveSoul helper, DateTimeOffset now)
    {
        EnsureActive();
        GetNeed(needId).Release(helper);
        Touch(now);
    }

    public void FulfilNeed(long needId, SensitiveSoul helper, DateTimeOffset now, long? offerId = null)
    {
        EnsureActive();
        GetNeed(needId).Fulfil(helper, now, offerId);
        Touch(now);
    }

    /// <summary>Cancels a need. Allowed to the reporter or a moderator.</summary>
    public void CancelNeed(long needId, SensitiveSoul actor, bool isModerator, DateTimeOffset now)
    {
        EnsureActive();
        EnsureReporterOrModerator(actor, isModerator);
        GetNeed(needId).Cancel();
        Touch(now);
    }

    /// <summary>Closes the report (the AB is no longer there…). Allowed to the reporter or a moderator.</summary>
    public void Close(SensitiveSoul actor, bool isModerator, DateTimeOffset now)
    {
        EnsureActive();
        EnsureReporterOrModerator(actor, isModerator);
        End(SoulInNeedStatus.Closed, now);
    }

    public bool IsInactiveAt(DateTimeOffset now) => IsActive && now - LastActivityAt >= InactivityPeriod;

    public void Expire(DateTimeOffset now)
    {
        if (!IsInactiveAt(now))
            throw new DomainException("soul-in-need.not-inactive", "Only an inactive report can expire.");

        End(SoulInNeedStatus.Expired, now);
    }

    public bool CanSeeExactPosition(string userId) =>
        IsActive && (ReportedBy.Is(userId)
                     || _needs.Any(n => n.Status == NeedStatus.TakenCharge && n.TakenChargeBy!.Is(userId)));

    public Need GetNeed(long needId) =>
        _needs.FirstOrDefault(n => n.Id == needId)
        ?? throw new DomainException("need.not-found", $"Need {needId} does not belong to this Soul In Need.");

    private void End(SoulInNeedStatus status, DateTimeOffset now)
    {
        foreach (var need in _needs.Where(n => n.IsPending))
            need.Cancel();

        // Privacy: the exact position is not kept once the report is over.
        ExactPosition = new GpsCoordinate(PublicPosition.Latitude, PublicPosition.Longitude);
        Status = status;
        LastActivityAt = now;
    }

    private void Touch(DateTimeOffset now)
    {
        if (now > LastActivityAt)
            LastActivityAt = now;
    }

    private void EnsureActive()
    {
        if (!IsActive)
            throw new DomainException("soul-in-need.not-active", "This Soul In Need report is no longer active.");
    }

    private void EnsureReporterOrModerator(SensitiveSoul actor, bool isModerator)
    {
        if (!isModerator && !ReportedBy.Is(actor.Id))
            throw new DomainForbiddenException("soul-in-need.not-reporter", "Only the reporter or a moderator can do this.");
    }

    private static string? NormalizeDescription(string? description)
    {
        if (string.IsNullOrWhiteSpace(description))
            return null;

        var trimmed = description.Trim();
        if (trimmed.Length > DescriptionMaxLength)
            throw new DomainException("soul-in-need.description-too-long", $"The description cannot exceed {DescriptionMaxLength} characters.");
        return trimmed;
    }
}
