using System.ComponentModel.DataAnnotations;

namespace CalvertKS700.Application.DTOs;

/// <summary>
/// Project data transfer object
/// </summary>
public sealed record ProjectDto
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public string ProjectPath { get; init; } = string.Empty;
    public string DefaultCulture { get; init; } = "fa-IR";
    public ProjectStatusDto Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public string CreatedBy { get; init; } = string.Empty;
    public DateTime? ModifiedAt { get; init; }
    public string? ModifiedBy { get; init; }
    public IReadOnlyList<string> Tags { get; init; } = [];
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
    public int SurveyCount { get; init; }
    public int DatasetCount { get; init; }
}

/// <summary>
/// Project status for DTO
/// </summary>
public enum ProjectStatusDto
{
    Active = 0,
    Archived = 1,
    Deleted = 2
}

/// <summary>
/// Create project request
/// </summary>
public sealed record CreateProjectRequest
{
    [Required]
    [MaxLength(256)]
    public string Name { get; init; } = string.Empty;

    [MaxLength(2000)]
    public string Description { get; init; } = string.Empty;

    [Required]
    [MaxLength(500)]
    public string ProjectPath { get; init; } = string.Empty;

    [MaxLength(10)]
    public string DefaultCulture { get; init; } = "fa-IR";

    public IReadOnlyList<string> Tags { get; init; } = [];
    public IReadOnlyDictionary<string, string> Metadata { get; init; } = new Dictionary<string, string>();
}

/// <summary>
/// Update project request
/// </summary>
public sealed record UpdateProjectRequest
{
    public string Id { get; init; } = string.Empty;

    [MaxLength(256)]
    public string? Name { get; init; }

    [MaxLength(2000)]
    public string? Description { get; init; }

    public ProjectStatusDto? Status { get; init; }

    public IReadOnlyList<string>? Tags { get; init; }
    public IReadOnlyDictionary<string, string>? Metadata { get; init; }
}

/// <summary>
/// Project list item for listings
/// </summary>
public sealed record ProjectListItem
{
    public string Id { get; init; } = string.Empty;
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public ProjectStatusDto Status { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? ModifiedAt { get; init; }
    public int SurveyCount { get; init; }
    public int DatasetCount { get; init; }
}