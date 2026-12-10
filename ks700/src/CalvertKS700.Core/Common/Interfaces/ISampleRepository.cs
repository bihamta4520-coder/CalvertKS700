using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.CoordinateGeometry;

namespace CalvertKS700.Core.Common.Interfaces;

/// <summary>
/// Repository interface for querying CanonicalSample entities
/// Provides access to sample data for 3D visualization and analysis
/// </summary>
public interface ISampleRepository
{
    /// <summary>
    /// Get all samples for a specific dataset version
    /// </summary>
    /// <param name="datasetVersionId">Dataset version identifier (ULID)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Read-only list of canonical samples</returns>
    Task<IReadOnlyList<CanonicalSample>> GetSamplesAsync(string datasetVersionId, CancellationToken ct = default);

    /// <summary>
    /// Get samples within a specific 3D region for a dataset version
    /// </summary>
    /// <param name="datasetVersionId">Dataset version identifier (ULID)</param>
    /// <param name="region">3D bounding box region to query</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Read-only list of canonical samples within the region</returns>
    Task<IReadOnlyList<CanonicalSample>> GetSamplesByRegionAsync(string datasetVersionId, BoundingBox3D region, CancellationToken ct = default);

    /// <summary>
    /// Get sample count for a specific dataset version
    /// </summary>
    /// <param name="datasetVersionId">Dataset version identifier (ULID)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Total number of samples</returns>
    Task<int> GetSampleCountAsync(string datasetVersionId, CancellationToken ct = default);

    /// <summary>
    /// Get samples with pagination for large datasets
    /// </summary>
    /// <param name="datasetVersionId">Dataset version identifier (ULID)</param>
    /// <param name="offset">Number of samples to skip</param>
    /// <param name="limit">Maximum number of samples to return</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Read-only list of canonical samples</returns>
    Task<IReadOnlyList<CanonicalSample>> GetSamplesPagedAsync(string datasetVersionId, int offset, int limit, CancellationToken ct = default);

    /// <summary>
    /// Get samples filtered by validity
    /// </summary>
    /// <param name="datasetVersionId">Dataset version identifier (ULID)</param>
    /// <param name="validity">Sample validity filter</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Read-only list of canonical samples</returns>
    Task<IReadOnlyList<CanonicalSample>> GetSamplesByValidityAsync(string datasetVersionId, SampleValidity validity, CancellationToken ct = default);

    /// <summary>
    /// Get interpolated samples for a dataset version
    /// </summary>
    /// <param name="datasetVersionId">Dataset version identifier (ULID)</param>
    /// <param name="ct">Cancellation token</param>
    /// <returns>Read-only list of interpolated canonical samples</returns>
    Task<IReadOnlyList<CanonicalSample>> GetInterpolatedSamplesAsync(string datasetVersionId, CancellationToken ct = default);
}