namespace CalvertKS700.Core.Common.Interfaces;

/// <summary>
/// Base interface for all domain entities with identity and audit fields
/// </summary>
public interface IEntity
{
    /// <summary>
    /// Unique identifier for the entity (ULID format for sortable, time-ordered IDs)
    /// </summary>
    string Id { get; }

    /// <summary>
    /// Timestamp when the entity was created (UTC)
    /// </summary>
    DateTime CreatedAt { get; }

    /// <summary>
    /// Identifier of the user or process that created this entity
    /// </summary>
    string CreatedBy { get; }

    /// <summary>
    /// Timestamp when the entity was last modified (UTC)
    /// </summary>
    DateTime? ModifiedAt { get; }

    /// <summary>
    /// Identifier of the user or process that last modified this entity
    /// </summary>
    string? ModifiedBy { get; }

    /// <summary>
    /// Soft delete flag - entities are never hard deleted to preserve audit trail
    /// </summary>
    bool IsDeleted { get; }
}

/// <summary>
/// Interface for entities that have a version for optimistic concurrency
/// </summary>
public interface IVersionedEntity : IEntity
{
    /// <summary>
    /// Version number for optimistic concurrency control
    /// </summary>
    long Version { get; }
}

/// <summary>
/// Interface for entities that track their source/provenance
/// </summary>
public interface IProvenanceTracked
{
    /// <summary>
    /// Reference to the source file or data that originated this entity
    /// </summary>
    string SourceReference { get; }

    /// <summary>
    /// Hash of the source data for integrity verification
    /// </summary>
    string SourceHash { get; }

    /// <summary>
    /// Version of the parser/importer that created this entity
    /// </summary>
    string ParserVersion { get; }
}