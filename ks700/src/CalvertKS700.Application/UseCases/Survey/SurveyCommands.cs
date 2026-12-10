using MediatR;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;

namespace CalvertKS700.Application.UseCases.Survey;

/// <summary>
/// Create survey command
/// </summary>
public sealed record CreateSurveyCommand : ICommand<Result<SurveyDto>>
{
    public CreateSurveyRequest Request { get; init; } = new();
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Update survey command
/// </summary>
public sealed record UpdateSurveyCommand : ICommand<Result<SurveyDto>>
{
    public UpdateSurveyRequest Request { get; init; } = new();
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Delete survey command (soft delete)
/// </summary>
public sealed record DeleteSurveyCommand : ICommand<Result>
{
    public string SurveyId { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Validate survey command
/// </summary>
public sealed record ValidateSurveyCommand : ICommand<Result<SurveyDto>>
{
    public string SurveyId { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
}