namespace AmeSensible.Domain.ValueObjects;

public abstract class ValueObject
{
    protected abstract IEnumerable<object?> GetAtomicValues();

    public override bool Equals(object? obj)
    {
        if (obj is null || obj.GetType() != GetType())
            return false;

        return GetAtomicValues().SequenceEqual(((ValueObject)obj).GetAtomicValues());
    }

    public override int GetHashCode()
    {
        var hash = new HashCode();
        foreach (var value in GetAtomicValues())
            hash.Add(value);
        return hash.ToHashCode();
    }

    public static bool operator ==(ValueObject? left, ValueObject? right) =>
        left is null ? right is null : left.Equals(right);

    public static bool operator !=(ValueObject? left, ValueObject? right) => !(left == right);
}
