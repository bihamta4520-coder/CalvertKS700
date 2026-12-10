using MediatR;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;

namespace CalvertKS700.Application.UseCases.Survey;

/// <summary>
/// Get survey by ID query
/// </summary>
public sealed record GetSurveyQuery : IQuery<Result<SurveyDto>>
{
    public string SurveyId { get; init; } = string.Empty;
}

/// <summary>
/// Get surveys by project query
/// </summary>
public sealed record GetSurveysByProjectQuery : IQuery<Result<IReadOnlyList<SurveyListItem>>>
{
    public string ProjectId { get; init; } = string.Empty;
    public SurveyStatusDto? StatusFilter { get; init; }
    public int Page { get; init; } = 1;
    public int PageSize { get; init; } = 50;
    public string? SearchTerm { get; init; }
    public string SortBy { get; init; } = "CreatedAt";
    public bool SortDescending { get; init; } = true;
}