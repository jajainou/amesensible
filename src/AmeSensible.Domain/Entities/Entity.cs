namespace AmeSensible.Domain.Entities;

public abstract class Entity
{
    public long Id { get; protected set; }

    public override bool Equals(object? obj)
    {
        if (obj is not Entity other || other.GetType() != GetType())
            return false;

        if (ReferenceEquals(this, other))
            return true;

        if (Id == 0 || other.Id == 0)
            return false;

        return Id == other.Id;
    }

    public static bool operator ==(Entity? a, Entity? b) =>
        a is null ? b is null : a.Equals(b);

    public static bool operator !=(Entity? a, Entity? b) => !(a == b);

    public override int GetHashCode() => HashCode.Combine(GetType(), Id);
}
