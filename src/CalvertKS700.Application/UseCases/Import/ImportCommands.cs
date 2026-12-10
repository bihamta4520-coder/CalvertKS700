using MediatR;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;

namespace CalvertKS700.Application.UseCases.Import;

/// <summary>
/// Pre-import analysis command
/// </summary>
public sealed record PreImportAnalysisCommand : ICommand<Result<PreImportAnalysisResponse>>
{
    public PreImportAnalysisRequest Request { get; init; } = new();
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Import CSV command
/// </summary>
public sealed record ImportCsvCommand : ICommand<Result<ImportResponse>>
{
    public ImportRequest Request { get; init; } = new();
    public string UserId { get; init; } = string.Empty;
}

/// <summary>
/// Cancel import command
/// </summary>
public sealed record CancelImportCommand : ICommand<Result>
{
    public string ImportId { get; init; } = string.Empty;
    public string UserId { get; init; } = string.Empty;
}