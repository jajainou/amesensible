namespace AmeSensible.Domain.ValueObjects;

/// <summary>What an INT did with the donations of others (its own donations are not counted).</summary>
/// <param name="InHands">Reserved, in stock or published again: not distributed yet.</param>
public sealed record IntermediaryActivity(int InHands, int Distributed, int Lost)
{
    public static readonly IntermediaryActivity None = new(0, 0, 0);
}
