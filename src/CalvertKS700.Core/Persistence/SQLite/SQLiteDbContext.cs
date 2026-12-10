using Microsoft.EntityFrameworkCore;
using CalvertKS700.Core.Domain.Project;
using CalvertKS700.Core.Domain.Survey;
using CalvertKS700.Core.Domain.CanonicalDataset;
using CalvertKS700.Core.Domain.Anomaly;
using CalvertKS700.Core.Domain.Hypothesis;
using CalvertKS700.Core.Domain.ProcessingLineage;
using CalvertKS700.Core.Domain.CoordinateGeometry;

namespace CalvertKS700.Core.Persistence.SQLite;

/// <summary>
/// Entity Framework Core DbContext for SQLite persistence
/// </summary>
public sealed class SQLiteDbContext : DbContext
{
    public DbSet<ProjectEntity> Projects { get; set; } = null!;
    public DbSet<SurveyEntity> Surveys { get; set; } = null!;
    public DbSet<CanonicalDatasetEntity> CanonicalDatasets { get; set; } = null!;
    public DbSet<CanonicalSampleEntity> CanonicalSamples { get; set; } = null!;
    public DbSet<AnomalyEntity> Anomalies { get; set; } = null!;
    public DbSet<HypothesisEntity> Hypotheses { get; set; } = null!;
    public DbSet<ProcessingRunEntity> ProcessingRuns { get; set; } = null!;
    public DbSet<ProcessingLineageEntity> ProcessingLineages { get; set; } = null!;

    private readonly string? _connectionString;

    public SQLiteDbContext(string connectionString)
    {
        _connectionString = connectionString;
    }

    public SQLiteDbContext(DbContextOptions<SQLiteDbContext> options) : base(options) { }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (!optionsBuilder.IsConfigured)
        {
            optionsBuilder.UseSqlite(_connectionString);
        }

        optionsBuilder.EnableSensitiveDataLogging(false);
        optionsBuilder.EnableDetailedErrors();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Project entity
        modelBuilder.Entity<ProjectEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(26).IsRequired(); // ULID length
            entity.Property(e => e.Name).HasMaxLength(256).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.ProjectPath).HasMaxLength(500).IsRequired();
            entity.Property(e => e.DatabaseFileName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ArchiveDirectoryName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ExportDirectoryName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.DefaultCulture).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Status).HasConversion<int>().IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModifiedAt);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.Version).IsRequired();

            // Tags and metadata as JSON
            entity.Property(e => e.TagsJson).HasColumnType("TEXT");
            entity.Property(e => e.MetadataJson).HasColumnType("TEXT");

            entity.HasIndex(e => e.Name);
            entity.HasIndex(e => e.Status);
        });

        // Survey entity
        modelBuilder.Entity<SurveyEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(26).IsRequired();
            entity.Property(e => e.ProjectId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.Name).HasMaxLength(256).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.OperatorNotes).HasMaxLength(5000);
            entity.Property(e => e.Status).HasConversion<int>().IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModifiedAt);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.Version).IsRequired();

            // Provenance
            entity.Property(e => e.SourceReference).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SourceHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.ParserVersion).HasMaxLength(50).IsRequired();

            // Device metadata as JSON
            entity.Property(e => e.DeviceJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.GeometryJson).HasColumnType("TEXT").IsRequired();

            entity.HasIndex(e => e.ProjectId);
            entity.HasIndex(e => e.Status);

            entity.HasOne(e => e.Project)
                .WithMany(p => p.Surveys)
                .HasForeignKey(e => e.ProjectId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CanonicalDataset entity
        modelBuilder.Entity<CanonicalDatasetEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(26).IsRequired();
            entity.Property(e => e.SurveyId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.VersionLabel).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.ParentDatasetVersionId).HasMaxLength(26);
            entity.Property(e => e.Status).HasConversion<int>().IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModifiedAt);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.Version).IsRequired();

            // Provenance
            entity.Property(e => e.SourceReference).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SourceHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.ParserVersion).HasMaxLength(50).IsRequired();

            // Complex objects as JSON
            entity.Property(e => e.ImportConfigJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.CoordinateSystemJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.StatisticsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.MissingDataMaskJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.ProcessingRunIdsJson).HasColumnType("TEXT").IsRequired();

            entity.HasIndex(e => e.SurveyId);
            entity.HasIndex(e => e.Status);

            entity.HasOne(e => e.Survey)
                .WithMany(s => s.Datasets)
                .HasForeignKey(e => e.SurveyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // CanonicalSample entity
        modelBuilder.Entity<CanonicalSampleEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(26).IsRequired();
            entity.Property(e => e.DatasetVersionId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.SurveyId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.SourceFileId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.Validity).HasConversion<int>().IsRequired();
            entity.Property(e => e.IntensityUnit).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CoordinateUnit).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModifiedAt);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).IsRequired();

            // Provenance
            entity.Property(e => e.SourceReference).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SourceHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.ParserVersion).HasMaxLength(50).IsRequired();

            // Coordinates
            entity.Property(e => e.OriginalX).IsRequired();
            entity.Property(e => e.OriginalY).IsRequired();
            entity.Property(e => e.OriginalZ).IsRequired();
            entity.Property(e => e.OriginalIntensity).IsRequired();
            entity.Property(e => e.NormalizedX).IsRequired();
            entity.Property(e => e.NormalizedY).IsRequired();
            entity.Property(e => e.NormalizedZ).IsRequired();
            entity.Property(e => e.NormalizedIntensity).IsRequired();
            entity.Property(e => e.DisplayX).IsRequired();
            entity.Property(e => e.DisplayY).IsRequired();
            entity.Property(e => e.DisplayZ).IsRequired();

            entity.Property(e => e.QualityScore);
            entity.Property(e => e.IsInterpolated).IsRequired();
            entity.Property(e => e.InterpolationMethod).HasMaxLength(100);
            entity.Property(e => e.InterpolationConfidence);
            entity.Property(e => e.OriginalRowIndex).IsRequired();

            // JSON fields
            entity.Property(e => e.AdditionalMetadataJson).HasColumnType("TEXT");
            entity.Property(e => e.ProcessingRunIdsJson).HasColumnType("TEXT");

            entity.HasIndex(e => e.DatasetVersionId);
            entity.HasIndex(e => e.SurveyId);
            entity.HasIndex(e => e.Validity);

            entity.HasOne(e => e.Dataset)
                .WithMany(d => d.Samples)
                .HasForeignKey(e => e.DatasetVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Anomaly entity
        modelBuilder.Entity<AnomalyEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(26).IsRequired();
            entity.Property(e => e.DatasetVersionId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.AnomalyId).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Category).HasConversion<int>().IsRequired();
            entity.Property(e => e.ReviewStatus).HasConversion<int>().IsRequired();
            entity.Property(e => e.ReviewNotes).HasMaxLength(5000);
            entity.Property(e => e.DetectionAlgorithm).HasMaxLength(100).IsRequired();
            entity.Property(e => e.DetectionAlgorithmVersion).HasMaxLength(50).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModifiedAt);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.Version).IsRequired();

            // Provenance
            entity.Property(e => e.SourceReference).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SourceHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.ParserVersion).HasMaxLength(50).IsRequired();

            // Geometry
            entity.Property(e => e.BoundingBoxMinX).IsRequired();
            entity.Property(e => e.BoundingBoxMinY).IsRequired();
            entity.Property(e => e.BoundingBoxMinZ).IsRequired();
            entity.Property(e => e.BoundingBoxMaxX).IsRequired();
            entity.Property(e => e.BoundingBoxMaxY).IsRequired();
            entity.Property(e => e.BoundingBoxMaxZ).IsRequired();
            entity.Property(e => e.CenterX).IsRequired();
            entity.Property(e => e.CenterY).IsRequired();
            entity.Property(e => e.CenterZ).IsRequired();

            entity.Property(e => e.MeasuredSampleCount).IsRequired();
            entity.Property(e => e.QualityScore).IsRequired();
            entity.Property(e => e.UncertaintyScore).IsRequired();

            // JSON fields
            entity.Property(e => e.IntensityRangeJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.IntensityStatsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.ShapeJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.ContinuityJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.SourceRowIndicesJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.SampleIdsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.DetectionParametersJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.AlternativeExplanationsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.TagsJson).HasColumnType("TEXT").IsRequired();

            entity.HasIndex(e => e.DatasetVersionId);
            entity.HasIndex(e => e.AnomalyId).IsUnique();
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.ReviewStatus);

            entity.HasOne(e => e.Dataset)
                .WithMany(d => d.Anomalies)
                .HasForeignKey(e => e.DatasetVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Hypothesis entity
        modelBuilder.Entity<HypothesisEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(26).IsRequired();
            entity.Property(e => e.DatasetVersionId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.HypothesisId).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Type).HasConversion<int>().IsRequired();
            entity.Property(e => e.Title).HasMaxLength(256).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(5000);
            entity.Property(e => e.Language).HasMaxLength(10).IsRequired();
            entity.Property(e => e.Source).HasConversion<int>().IsRequired();
            entity.Property(e => e.ReviewStatus).HasConversion<int>().IsRequired();
            entity.Property(e => e.ReviewNotes).HasMaxLength(5000);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModifiedAt);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).IsRequired();
            entity.Property(e => e.Version).IsRequired();

            // Provenance
            entity.Property(e => e.SourceReference).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SourceHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.ParserVersion).HasMaxLength(50).IsRequired();

            entity.Property(e => e.EvidenceStrength).IsRequired();

            // JSON fields
            entity.Property(e => e.AnomalyIdsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.SupportingEvidenceJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.ContradictingEvidenceJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.AlternativeHypothesisIdsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.AssumptionsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.UnknownsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.VerificationStepsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.ConfidenceJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.AIModelInfoJson).HasColumnType("TEXT");

            entity.HasIndex(e => e.DatasetVersionId);
            entity.HasIndex(e => e.HypothesisId).IsUnique();
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.ReviewStatus);

            entity.HasOne(e => e.Dataset)
                .WithMany(d => d.Hypotheses)
                .HasForeignKey(e => e.DatasetVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // ProcessingRun entity
        modelBuilder.Entity<ProcessingRunEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(26).IsRequired();
            entity.Property(e => e.InputDatasetVersionId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.OutputDatasetVersionId).HasMaxLength(26);
            entity.Property(e => e.AlgorithmName).HasMaxLength(100).IsRequired();
            entity.Property(e => e.AlgorithmVersion).HasMaxLength(50).IsRequired();
            entity.Property(e => e.Category).HasConversion<int>().IsRequired();
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.Property(e => e.Status).HasConversion<int>().IsRequired();
            entity.Property(e => e.IsReversible).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();
            entity.Property(e => e.ModifiedAt);
            entity.Property(e => e.ModifiedBy).HasMaxLength(100);
            entity.Property(e => e.IsDeleted).IsRequired();

            // Provenance
            entity.Property(e => e.SourceReference).HasMaxLength(500).IsRequired();
            entity.Property(e => e.SourceHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.ParserVersion).HasMaxLength(50).IsRequired();

            entity.Property(e => e.DurationMs).IsRequired();
            entity.Property(e => e.PeakMemoryBytes).IsRequired();

            // JSON fields
            entity.Property(e => e.ParametersJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.InputValidationJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.OutputValidationJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.WarningsJson).HasColumnType("TEXT").IsRequired();
            entity.Property(e => e.ErrorsJson).HasColumnType("TEXT").IsRequired();

            entity.HasIndex(e => e.InputDatasetVersionId);
            entity.HasIndex(e => e.OutputDatasetVersionId);
            entity.HasIndex(e => e.Status);
        });

        // ProcessingLineage entity
        modelBuilder.Entity<ProcessingLineageEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasMaxLength(26).IsRequired();
            entity.Property(e => e.DatasetVersionId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.ImportRunId).HasMaxLength(26).IsRequired();
            entity.Property(e => e.IsComplete).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.CreatedBy).HasMaxLength(100).IsRequired();

            entity.Property(e => e.ProcessingRunIdsJson).HasColumnType("TEXT").IsRequired();

            entity.HasIndex(e => e.DatasetVersionId).IsUnique();

            entity.HasOne(e => e.Dataset)
                .WithOne(d => d.Lineage)
                .HasForeignKey<ProcessingLineageEntity>(e => e.DatasetVersionId)
                .OnDelete(DeleteBehavior.Cascade);
        });
    }
}