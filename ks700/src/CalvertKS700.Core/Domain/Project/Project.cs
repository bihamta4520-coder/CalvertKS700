using CalvertKS700.Core.Common;
using CalvertKS700.Core.Common.Interfaces;

namespace CalvertKS700.Core.Domain.Project;

/// <summary>
/// Represents a KS700 project containing one or more surveys
/// Project is the top-level container for all analysis work
/// </summary>
public sealed record Project : VersionedEntityBase<Project>
{
    /// <summary>
    /// Human-readable project name
    /// </summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>
    /// Optional project description
    /// </summary>
    public string Description { get; init; } = string.Empty;

    /// <summary>
    /// Project status
    /// </summary>
    public ProjectStatus Status { get; init; } = ProjectStatus.Active;

    /// <summary>
    /// Default culture for this project (fa-IR for Persian, en-US for English)
    /// </summary>
    public string DefaultCulture { get; init; } = "fa-IR";

    /// <summary>
    /// File system path to the project directory
    /// </summary>
    public string ProjectPath { get; init; } = string.Empty;

    /// <summary>
    /// Database file name (relative to ProjectPath)
    /// </summary>
    public string DatabaseFileName { get; init; } = "project.db";

    /// <summary>
    /// Archive directory for immutable source files (relative to ProjectPath)
    /// </summary>
    public string ArchiveDirectoryName { get; init; } = "archive";

    /// <summary>
    /// Export directory for reports and outputs (relative to ProjectPath)
    /// </summary>
    public string ExportDirectoryName { get; init; } = "exports";

    /// <summary>
    /// Tags for categorization and search
    /// </summary>
    public IReadOnlyList<string> Tags { get; init; } = [];

    /// <summary>
    /// Custom metadata as key-value pairs
    /// </summary>
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();

    /// <summary>
    /// Creates a new project with required fields
    /// </summary>
    public static Project Create(string name, string projectPath, string createdBy, string? description = null)
    {
        var project = new Project
        {
            Name = name,
            Description = description ?? string.Empty,
            ProjectPath = projectPath,
            CreatedBy = createdBy,
            DatabaseFileName = "project.db",
            ArchiveDirectoryName = "archive",
            ExportDirectoryName = "exports",
            DefaultCulture = "fa-IR"
        };

        return project;
    }

    /// <summary>
    /// Returns a new project with updated name
    /// </summary>
    public Project WithName(string name, string modifiedBy)
    {
        return this with
        {
            Name = name,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new project with updated status
    /// </summary>
    public Project WithStatus(ProjectStatus status, string modifiedBy)
    {
        return this with
        {
            Status = status,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new project with updated description
    /// </summary>
    public Project WithDescription(string description, string modifiedBy)
    {
        return this with
        {
            Description = description,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new project with added tag
    /// </summary>
    public Project WithTagAdded(string tag, string modifiedBy)
    {
        if (Tags.Contains(tag))
            return this;

        return this with
        {
            Tags = Tags.Append(tag).ToArray(),
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new project with removed tag
    /// </summary>
    public Project WithTagRemoved(string tag, string modifiedBy)
    {
        return this with
        {
            Tags = Tags.Where(t => t != tag).ToArray(),
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Returns a new project with updated metadata
    /// </summary>
    public Project WithMetadata(string key, string value, string modifiedBy)
    {
        var newMetadata = new Dictionary<string, string>(Metadata)
        {
            [key] = value
        };

        return this with
        {
            Metadata = newMetadata,
            Version = Version + 1,
            ModifiedAt = DateTime.UtcNow,
            ModifiedBy = modifiedBy
        };
    }

    /// <summary>
    /// Gets the full path to the project database
    /// </summary>
    public string GetDatabasePath() => Path.Combine(ProjectPath, DatabaseFileName);

    /// <summary>
    /// Gets the full path to the archive directory
    /// </summary>
    public string GetArchivePath() => Path.Combine(ProjectPath, ArchiveDirectoryName);

    /// <summary>
    /// Gets the full path to the export directory
    /// </summary>
    public string GetExportPath() => Path.Combine(ProjectPath, ExportDirectoryName);
}

/// <summary>
/// Project lifecycle status
/// </summary>
public enum ProjectStatus
{
    /// <summary>
    /// Project is actively being worked on
    /// </summary>
    Active,

    /// <summary>
    /// Project is archived (read-only)
    /// </summary>
    Archived,

    /// <summary>
    /// Project is marked for deletion but not yet removed
    /// </summary>
    Deleted
}