using MediatR;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;

namespace CalvertKS700.Application.UseCases.Project;

/// <summary>
/// Get project by ID query
/// </summary>
public sealed record GetProjectQuery : IQuery<Result<ProjectDto>>
{
    public string ProjectId { get; init; } = string.Empty;
}

/// <summary>
/// Get project list query
/// </summary>
public sealed record GetProjectListQuery : IQuery<Result<IReadOnlyList<ProjectListItem>>>
{
    public ProjectStatusDto? StatusFilter { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
    public string? SearchTerm { get; init; }
    public string SortBy { get; init; } = "CreatedAt";
    public bool SortDescending { get; init; } = true;
}

/// <summary>
/// Get project with surveys query
/// </summary>
public sealed record GetProjectWithSurveysQuery : IQuery<Result<ProjectDto>>
{
    public string ProjectId { get; init; } = string.Empty;
}

/// <summary>
/// Get project statistics query
/// </summary>
public sealed record GetProjectStatisticsQuery : IQuery<Result<ProjectStatisticsDto>>
{
    public string ProjectId { get; init; } = string.Empty;
}

/// <summary>
/// Project statistics DTO
/// </summary>
public sealed record ProjectStatisticsDto
{
    public int TotalSurveys { get; init; }
    public int TotalDatasets { get; init; }
    public int TotalAnomalies { get; init; }
    public int TotalHypotheses { get; init; }
    public int TotalSamples { get; init; }
    public long TotalDataSizeBytes { get; init; }
    public DateTime? LastImportDate { get; init; }
    public DateTime? LastProcessingDate { get; init; }
}