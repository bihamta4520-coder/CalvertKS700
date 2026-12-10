namespace CalvertKS700.Core.Common.Events;

/// <summary>
/// Marker interface for all domain events
/// Domain events represent something that has happened in the domain
/// </summary>
public interface IDomainEvent
{
    /// <summary>
    /// Unique identifier for this event occurrence
    /// </summary>
    string EventId { get; }

    /// <summary>
    /// Timestamp when the event occurred (UTC)
    /// </summary>
    DateTime OccurredAt { get; }

    /// <summary>
    /// Identifier of the entity that triggered this event
    /// </summary>
    string EntityId { get; }

    /// <summary>
    /// Type name of the entity
    /// </summary>
    string EntityType { get; }

    /// <summary>
    /// Version of the entity when the event was raised
    /// </summary>
    long EntityVersion { get; }
}

/// <summary>
/// Base implementation for domain events
/// </summary>
public abstract record DomainEventBase : IDomainEvent
{
    public string EventId { get; init; } = System.Ulid.NewUlid().ToString();
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
    public string EntityId { get; init; } = string.Empty;
    public string EntityType { get; init; } = string.Empty;
    public long EntityVersion { get; init; }
}