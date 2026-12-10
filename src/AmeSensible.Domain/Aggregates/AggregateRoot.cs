using AmeSensible.Domain.DomainEvents;
using AmeSensible.Domain.Entities;

namespace AmeSensible.Domain.Aggregates;

/// <summary>
/// Base class for aggregate roots. Repositories exist only for aggregate roots.
/// </summary>
public abstract class AggregateRoot : Entity
{
    private readonly List<IDomainEvent> _domainEvents = [];

    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    protected void RaiseDomainEvent(IDomainEvent domainEvent) => _domainEvents.Add(domainEvent);

    public void ClearDomainEvents() => _domainEvents.Clear();
}
