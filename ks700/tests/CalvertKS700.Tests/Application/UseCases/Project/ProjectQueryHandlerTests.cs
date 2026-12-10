using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using CalvertKS700.Application.Common.Interfaces;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Application.UseCases.Project;
using CalvertKS700.Core.Domain.Project;
using CalvertKS700.Core.Persistence.SQLite;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Moq;
using Serilog;
using Xunit;

namespace CalvertKS700.Tests.Application.UseCases.Project;

/// <summary>
/// Tests for Project query handlers
/// </summary>
public sealed class ProjectQueryHandlerTests
{
    private readonly DbContextOptions<SQLiteDbContext> _dbContextOptions;

    public ProjectQueryHandlerTests()
    {
        _dbContextOptions = new DbContextOptionsBuilder<SQLiteDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
    }

    private SQLiteDbContext CreateDbContext() => new(_dbContextOptions);

    [Fact]
    public async Task GetProjectQueryHandler_ExistingProject_ReturnsSuccess()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();

        // Create project first
        var createHandler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);
        var createCommand = new CreateProjectCommand
        {
            Request = new CreateProjectRequest
            {
                Name = "Test Project",
                Description = "A test project",
                ProjectPath = "/tmp/test-projects",
                DefaultCulture = "en-US",
                Tags = new[] { "test" },
                Metadata = new Dictionary<string, string> { ["key"] = "value" }
            },
            UserId = "test-user"
        };

        var createResult = await createHandler.Handle(createCommand, CancellationToken.None);
        createResult.IsSuccess.Should().BeTrue();

        var projectId = createResult.Value!.Id;

        // Query project
        var handler = new GetProjectQueryHandler(dbContext, loggerMock.Object);
        var query = new GetProjectQuery { ProjectId = projectId };

        // Act
        var queryResult = await handler.Handle(query, CancellationToken.None);

        // Assert
        queryResult.IsSuccess.Should().BeTrue();
        queryResult.Value.Should().NotBeNull();
        queryResult.Value!.Id.Should().Be(projectId);
        queryResult.Value.Name.Should().Be("Test Project");
        queryResult.Value.Description.Should().Be("A test project");
        queryResult.Value.DefaultCulture.Should().Be("en-US");
        queryResult.Value.Status.Should().Be(ProjectStatusDto.Active);
        queryResult.Value.Tags.Should().BeEquivalentTo(new[] { "test" });
        queryResult.Value.Metadata.Should().ContainKey("key").WhoseValue.Should().Be("value");
        queryResult.Value.SurveyCount.Should().Be(0);
        queryResult.Value.DatasetCount.Should().Be(0);
    }

    [Fact]
    public async Task GetProjectQueryHandler_NonExistentProject_ReturnsFailure()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();
        var handler = new GetProjectQueryHandler(dbContext, loggerMock.Object);
        var query = new GetProjectQuery { ProjectId = "NON-EXISTENT-ID" };

        // Act
        var queryResult = await handler.Handle(query, CancellationToken.None);

        // Assert
        queryResult.IsSuccess.Should().BeFalse();
        queryResult.Error.Should().Be("Project not found");
    }

    [Fact]
    public async Task GetProjectListQueryHandler_ReturnsAllProjects()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();

        // Create multiple projects
        var createHandler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);
        var projectIds = new List<string>();

        for (int i = 1; i <= 5; i++)
        {
            var createCommand = new CreateProjectCommand
            {
                Request = new CreateProjectRequest
                {
                    Name = $"Project {i}",
                    Description = $"Description {i}",
                    ProjectPath = "/tmp/test-projects",
                    DefaultCulture = "en-US"
                },
                UserId = "test-user"
            };
            var createResult = await createHandler.Handle(createCommand, CancellationToken.None);
            createResult.IsSuccess.Should().BeTrue();
            projectIds.Add(createResult.Value!.Id);
        }

        // Query all projects
        var handler = new GetProjectListQueryHandler(dbContext, loggerMock.Object);
        var query = new GetProjectListQuery { Page = 1, PageSize = 10 };

        // Act
        var listResult = await handler.Handle(query, CancellationToken.None);

        // Assert
        listResult.IsSuccess.Should().BeTrue();
        listResult.Value.Should().NotBeNull();
        listResult.Value!.Should().HaveCount(5);
    }

    [Fact]
    public async Task GetProjectListQueryHandler_FiltersByStatus()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();

        // Create projects
        var createHandler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);
        var activeProjectId = (await createHandler.Handle(new CreateProjectCommand
        {
            Request = new CreateProjectRequest { Name = "Active Project", ProjectPath = "/tmp" },
            UserId = "test-user"
        }, CancellationToken.None)).Value!.Id;

        var archiveProjectId = (await createHandler.Handle(new CreateProjectCommand
        {
            Request = new CreateProjectRequest { Name = "Archive Project", ProjectPath = "/tmp" },
            UserId = "test-user"
        }, CancellationToken.None)).Value!.Id;

        // Archive one project
        var archiveHandler = new ArchiveProjectCommandHandler(dbContext, loggerMock.Object);
        await archiveHandler.Handle(new ArchiveProjectCommand { ProjectId = archiveProjectId, UserId = "test-user" }, CancellationToken.None);

        // Query only active
        var handler = new GetProjectListQueryHandler(dbContext, loggerMock.Object);
        var query = new GetProjectListQuery { Page = 1, PageSize = 10, StatusFilter = ProjectStatusDto.Active };

        // Act
        var filterResult = await handler.Handle(query, CancellationToken.None);

        // Assert
        filterResult.IsSuccess.Should().BeTrue();
        filterResult.Value.Should().NotBeNull();
        filterResult.Value!.Should().HaveCount(1);
        filterResult.Value![0].Id.Should().Be(activeProjectId);
        filterResult.Value![0].Status.Should().Be(ProjectStatusDto.Active);
    }

    [Fact]
    public async Task GetProjectListQueryHandler_SearchTerm_FiltersByName()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();

        // Create projects
        var createHandler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);
        await createHandler.Handle(new CreateProjectCommand
        {
            Request = new CreateProjectRequest { Name = "Alpha Project", ProjectPath = "/tmp" },
            UserId = "test-user"
        }, CancellationToken.None);
        await createHandler.Handle(new CreateProjectCommand
        {
            Request = new CreateProjectRequest { Name = "Beta Project", ProjectPath = "/tmp" },
            UserId = "test-user"
        }, CancellationToken.None);
        await createHandler.Handle(new CreateProjectCommand
        {
            Request = new CreateProjectRequest { Name = "Gamma Project", ProjectPath = "/tmp" },
            UserId = "test-user"
        }, CancellationToken.None);

        // Query with search term
        var handler = new GetProjectListQueryHandler(dbContext, loggerMock.Object);
        var query = new GetProjectListQuery { Page = 1, PageSize = 10, SearchTerm = "Alpha" };

        // Act
        var searchResult = await handler.Handle(query, CancellationToken.None);

        // Assert
        searchResult.IsSuccess.Should().BeTrue();
        searchResult.Value.Should().NotBeNull();
        searchResult.Value!.Should().HaveCount(1);
        searchResult.Value![0].Name.Should().Be("Alpha Project");
    }

    [Fact]
    public async Task GetProjectListQueryHandler_Sorting_WorksCorrectly()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();

        // Create projects
        var createHandler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);
        await createHandler.Handle(new CreateProjectCommand
        {
            Request = new CreateProjectRequest { Name = "C Project", ProjectPath = "/tmp" },
            UserId = "test-user"
        }, CancellationToken.None);
        await createHandler.Handle(new CreateProjectCommand
        {
            Request = new CreateProjectRequest { Name = "A Project", ProjectPath = "/tmp" },
            UserId = "test-user"
        }, CancellationToken.None);
        await createHandler.Handle(new CreateProjectCommand
        {
            Request = new CreateProjectRequest { Name = "B Project", ProjectPath = "/tmp" },
            UserId = "test-user"
        }, CancellationToken.None);

        // Query with sorting by Name ascending
        var handler = new GetProjectListQueryHandler(dbContext, loggerMock.Object);
        var query = new GetProjectListQuery { Page = 1, PageSize = 10, SortBy = "Name", SortDescending = false };

        // Act
        var sortResult = await handler.Handle(query, CancellationToken.None);

        // Assert
        sortResult.IsSuccess.Should().BeTrue();
        sortResult.Value.Should().NotBeNull();
        sortResult.Value!.Should().HaveCount(3);
        sortResult.Value![0].Name.Should().Be("A Project");
        sortResult.Value![1].Name.Should().Be("B Project");
        sortResult.Value![2].Name.Should().Be("C Project");
    }

    [Fact]
    public async Task GetProjectWithSurveysQueryHandler_ReturnsProjectWithSurveys()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();

        // Create project
        var createHandler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);
        var createCommand = new CreateProjectCommand
        {
            Request = new CreateProjectRequest
            {
                Name = "Test Project",
                ProjectPath = "/tmp/test-projects"
            },
            UserId = "test-user"
        };

        var createResult = await createHandler.Handle(createCommand, CancellationToken.None);
        createResult.IsSuccess.Should().BeTrue();

        var projectId = createResult.Value!.Id;

        // Query with surveys
        var handler = new GetProjectWithSurveysQueryHandler(dbContext, loggerMock.Object);
        var query = new GetProjectWithSurveysQuery { ProjectId = projectId };

        // Act
        var surveyResult = await handler.Handle(query, CancellationToken.None);

        // Assert
        surveyResult.IsSuccess.Should().BeTrue();
        surveyResult.Value.Should().NotBeNull();
        surveyResult.Value!.Id.Should().Be(projectId);
        surveyResult.Value.SurveyCount.Should().Be(0);
        surveyResult.Value.DatasetCount.Should().Be(0);
    }

    [Fact]
    public async Task GetProjectStatisticsQueryHandler_ReturnsStatistics()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();

        // Create project
        var createHandler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);
        var createCommand = new CreateProjectCommand
        {
            Request = new CreateProjectRequest
            {
                Name = "Test Project",
                ProjectPath = "/tmp/test-projects"
            },
            UserId = "test-user"
        };

        var createResult = await createHandler.Handle(createCommand, CancellationToken.None);
        createResult.IsSuccess.Should().BeTrue();

        var projectId = createResult.Value!.Id;

        // Query statistics
        var handler = new GetProjectStatisticsQueryHandler(dbContext, loggerMock.Object);
        var query = new GetProjectStatisticsQuery { ProjectId = projectId };

        // Act
        var statsResult = await handler.Handle(query, CancellationToken.None);

        // Assert
        statsResult.IsSuccess.Should().BeTrue();
        statsResult.Value.Should().NotBeNull();
        statsResult.Value!.TotalSurveys.Should().Be(0);
        statsResult.Value.TotalDatasets.Should().Be(0);
        statsResult.Value.TotalAnomalies.Should().Be(0);
        statsResult.Value.TotalHypotheses.Should().Be(0);
        statsResult.Value.TotalSamples.Should().Be(0);
        statsResult.Value.TotalDataSizeBytes.Should().BeGreaterThanOrEqualTo(0);
    }
}