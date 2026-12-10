using MediatR;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;

namespace CalvertKS700.Application.UseCases.Project;

/// <summary>
/// Create project command
/// </summary>
public sealed record CreateProjectCommand : ICommand<Result<ProjectDto>>
{
    public CreateProjectRequest Request { get; init; } = new();
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Update project command
/// </summary>
public sealed record UpdateProjectCommand : ICommand<Result<ProjectDto>>
{
    public UpdateProjectRequest Request { get; init; } = new();
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Delete project command (soft delete)
/// </summary>
public sealed record DeleteProjectCommand : ICommand<Result>
{
    public string ProjectId { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Archive project command
/// </summary>
public sealed record ArchiveProjectCommand : ICommand<Result<ProjectDto>>
{
    public string ProjectId { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Restore project command
/// </summary>
public sealed record RestoreProjectCommand : ICommand<Result<ProjectDto>>
{
    public string ProjectId { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
}