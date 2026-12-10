using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using CalvertKS700.Core.Common.Interfaces;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.CoordinateGeometry;

namespace CalvertKS700.Core.Persistence.SQLite;

/// <summary>
/// Entity Framework Core implementation of ISampleRepository
/// </summary>
public sealed class EfSampleRepository : ISampleRepository
{
    private readonly SQLiteDbContext _context;

    public EfSampleRepository(SQLiteDbContext context)
    {
        _context = context;
    }

    public async Task<IReadOnlyList<CanonicalSample>> GetSamplesAsync(string datasetVersionId, CancellationToken ct = default)
    {
        var entities = await _context.CanonicalSamples
            .AsNoTracking()
            .Where(s => s.DatasetVersionId == datasetVersionId && !s.IsDeleted)
            .OrderBy(s => s.OriginalRowIndex)
            .ToListAsync(ct);

        return entities.Select(MapToDomain).ToList();
    }

    public async Task<IReadOnlyList<CanonicalSample>> GetSamplesByRegionAsync(string datasetVersionId, BoundingBox3D region, CancellationToken ct = default)
    {
        var entities = await _context.CanonicalSamples
            .AsNoTracking()
            .Where(s => s.DatasetVersionId == datasetVersionId
                     && !s.IsDeleted
                     && s.DisplayX >= region.Min.X && s.DisplayX <= region.Max.X
                     && s.DisplayY >= region.Min.Y && s.DisplayY <= region.Max.Y
                     && s.DisplayZ >= region.Min.Z && s.DisplayZ <= region.Max.Z)
            .OrderBy(s => s.OriginalRowIndex)
            .ToListAsync(ct);

        return entities.Select(MapToDomain).ToList();
    }

    public async Task<int> GetSampleCountAsync(string datasetVersionId, CancellationToken ct = default)
    {
        return await _context.CanonicalSamples
            .AsNoTracking()
            .Where(s => s.DatasetVersionId == datasetVersionId && !s.IsDeleted)
            .CountAsync(ct);
    }

    public async Task<IReadOnlyList<CanonicalSample>> GetSamplesPagedAsync(string datasetVersionId, int offset, int limit, CancellationToken ct = default)
    {
        var entities = await _context.CanonicalSamples
            .AsNoTracking()
            .Where(s => s.DatasetVersionId == datasetVersionId && !s.IsDeleted)
            .OrderBy(s => s.OriginalRowIndex)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(ct);

        return entities.Select(MapToDomain).ToList();
    }

    public async Task<IReadOnlyList<CanonicalSample>> GetSamplesByValidityAsync(string datasetVersionId, SampleValidity validity, CancellationToken ct = default)
    {
        var entities = await _context.CanonicalSamples
            .AsNoTracking()
            .Where(s => s.DatasetVersionId == datasetVersionId && !s.IsDeleted && s.Validity == validity)
            .OrderBy(s => s.OriginalRowIndex)
            .ToListAsync(ct);

        return entities.Select(MapToDomain).ToList();
    }

    public async Task<IReadOnlyList<CanonicalSample>> GetInterpolatedSamplesAsync(string datasetVersionId, CancellationToken ct = default)
    {
        var entities = await _context.CanonicalSamples
            .AsNoTracking()
            .Where(s => s.DatasetVersionId == datasetVersionId && !s.IsDeleted && s.IsInterpolated)
            .OrderBy(s => s.OriginalRowIndex)
            .ToListAsync(ct);

        return entities.Select(MapToDomain).ToList();
    }

    private static CanonicalSample MapToDomain(CanonicalSampleEntity entity)
    {
        return new CanonicalSample
        {
            Id = entity.Id,
            DatasetVersionId = entity.DatasetVersionId,
            SurveyId = entity.SurveyId,
            SourceFileId = entity.SourceFileId,
            OriginalRowIndex = entity.OriginalRowIndex,
            OriginalX = entity.OriginalX,
            OriginalY = entity.OriginalY,
            OriginalZ = entity.OriginalZ,
            OriginalIntensity = entity.OriginalIntensity,
            NormalizedX = entity.NormalizedX,
            NormalizedY = entity.NormalizedY,
            NormalizedZ = entity.NormalizedZ,
            NormalizedIntensity = entity.NormalizedIntensity,
            DisplayX = entity.DisplayX,
            DisplayY = entity.DisplayY,
            DisplayZ = entity.DisplayZ,
            Validity = entity.Validity,
            QualityScore = entity.QualityScore,
            IntensityUnit = entity.IntensityUnit,
            CoordinateUnit = entity.CoordinateUnit,
            ProcessingRunIds = entity.ProcessingRunIds,
            IsInterpolated = entity.IsInterpolated,
            InterpolationMethod = entity.InterpolationMethod,
            InterpolationConfidence = entity.InterpolationConfidence,
            AdditionalMetadata = entity.AdditionalMetadata,
            SourceReference = entity.SourceReference,
            SourceHash = entity.SourceHash,
            ParserVersion = entity.ParserVersion,
            CreatedAt = entity.CreatedAt,
            CreatedBy = entity.CreatedBy,
            ModifiedAt = entity.ModifiedAt,
            ModifiedBy = entity.ModifiedBy,
            IsDeleted = entity.IsDeleted
        };
    }
}