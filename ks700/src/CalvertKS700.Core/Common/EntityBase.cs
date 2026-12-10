using System.Text.Json.Serialization;
using CalvertKS700.Core.Common.Interfaces;

namespace CalvertKS700.Core.Common;

/// <summary>
/// Base implementation for all domain entities
/// Uses ULID for sortable, time-ordered unique identifiers
/// </summary>
public abstract record EntityBase<TDerived> : IEntity where TDerived : EntityBase<TDerived>
{
    /// <summary>
    /// Unique identifier - generated as ULID for time-ordered sorting
    /// </summary>
    public string Id { get; init; } = System.Ulid.NewUlid().ToString();

    /// <summary>
    /// Creation timestamp in UTC
    /// </summary>
    public DateTime CreatedAt { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Creator identifier (user ID, system process, etc.)
    /// </summary>
    public string CreatedBy { get; init; } = "System";

    /// <summary>
    /// Last modification timestamp in UTC
    /// </summary>
    public DateTime? ModifiedAt { get; init; }

    /// <summary>
    /// Last modifier identifier
    /// </summary>
    public string? ModifiedBy { get; init; }

    /// <summary>
    /// Soft delete flag - preserves audit trail
    /// </summary>
    public bool IsDeleted { get; init; }

    /// <summary>
    /// Creates a new entity with updated modification tracking
    /// </summary>
    protected TDerived WithModification(string modifiedBy)
    {
        return (TDerived)(object)this with
        {
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Creates a soft-deleted copy of this entity
    /// </summary>
    protected TDerived WithDeletion(string deletedBy)
    {
        return (TDerived)(object)this with
        {
            IsDeleted = true,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = deletedBy
        };
    }
}

/// <summary>
/// Versioned entity base for optimistic concurrency
/// </summary>
public abstract record VersionedEntityBase<TDerived> : EntityBase<TDerived>, IVersionedEntity where TDerived : VersionedEntityBase<TDerived>
{
    /// <summary>
    /// Version number for optimistic concurrency control
    /// </summary>
    public long Version { get; init; } = 1;

    /// <summary>
    /// Creates a new version with incremented version number
    /// </summary>
    protected TDerived WithVersionIncrement(string modifiedBy)
    {
        return (TDerived)(object)this with
        {
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }
}