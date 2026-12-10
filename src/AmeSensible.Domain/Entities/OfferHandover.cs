using AmeSensible.Domain.ValueObjects;

namespace AmeSensible.Domain.Entities;

/// <summary>
/// Trace of an offer changing hands (AS → INT, INT → INT). Part of the <c>Offer</c> aggregate.
/// </summary>
public sealed class OfferHandover : Entity
{
    // Required by EF Core
    private OfferHandover()
    {
    }

    internal OfferHandover(SensitiveSoul from, SensitiveSoul to, DateTimeOffset at)
    {
        From = from;
        To = to;
        At = at;
    }

    public SensitiveSoul From { get; private set; } = null!;
    public SensitiveSoul To { get; private set; } = null!;
    public DateTimeOffset At { get; private set; }
}
