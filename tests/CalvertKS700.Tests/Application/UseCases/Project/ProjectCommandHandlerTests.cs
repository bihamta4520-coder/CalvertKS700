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
/// Tests for Project command handlers
/// </summary>
public sealed class ProjectCommandHandlerTests
{
    private readonly DbContextOptions<SQLiteDbContext> _dbContextOptions;

    public ProjectCommandHandlerTests()
    {
        _dbContextOptions = new DbContextOptionsBuilder<SQLiteDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;
    }

    private SQLiteDbContext CreateDbContext() => new(_dbContextOptions);

    [Fact]
    public async Task CreateProjectCommandHandler_ValidRequest_ReturnsSuccess()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();
        var handler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);

        var command = new CreateProjectCommand
        {
            Request = new CreateProjectRequest
            {
                Name = "Test Project",
                Description = "A test project",
                ProjectPath = "/tmp/test-projects",
                DefaultCulture = "en-US",
                Tags = new[] { "test", "demo" },
                Metadata = new Dictionary<string, string> { ["key"] = "value" }
            },
            UserId = "test-user"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Name.Should().Be("Test Project");
        result.Value.Description.Should().Be("A test project");
        result.Value.DefaultCulture.Should().Be("en-US");
        result.Value.Status.Should().Be(ProjectStatusDto.Active);
        result.Value.CreatedBy.Should().Be("test-user");
        result.Value.Tags.Should().BeEquivalentTo(new[] { "test", "demo" });
        result.Value.Metadata.Should().ContainKey("key").WhoseValue.Should().Be("value");
        result.Value.Id.Should().NotBeNullOrEmpty();

        // Verify project was persisted
        var savedProject = await dbContext.Projects.FirstOrDefaultAsync(p => p.Id == result.Value.Id);
        savedProject.Should().NotBeNull();
        savedProject!.Name.Should().Be("Test Project");
        savedProject.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateProjectCommandHandler_ValidRequest_ReturnsSuccess()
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
                Name = "Original Name",
                Description = "Original Description",
                ProjectPath = "/tmp/test-projects",
                DefaultCulture = "en-US"
            },
            UserId = "test-user"
        };

        var createResult = await createHandler.Handle(createCommand, CancellationToken.None);
        createResult.IsSuccess.Should().BeTrue();

        var projectId = createResult.Value!.Id;

        // Update project
        var updateHandler = new UpdateProjectCommandHandler(dbContext, loggerMock.Object);
        var updateCommand = new UpdateProjectCommand
        {
            Request = new UpdateProjectRequest
            {
                Id = projectId,
                Name = "Updated Name",
                Description = "Updated Description",
                Status = ProjectStatusDto.Archived,
                Tags = new[] { "updated" },
                Metadata = new Dictionary<string, string> { ["newKey"] = "newValue" }
            },
            UserId = "test-user"
        };

        // Act
        var result = await updateHandler.Handle(updateCommand, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Name.Should().Be("Updated Name");
        result.Value.Description.Should().Be("Updated Description");
        result.Value.Status.Should().Be(ProjectStatusDto.Archived);
        result.Value.Tags.Should().BeEquivalentTo(new[] { "updated" });
        result.Value.Metadata.Should().ContainKey("newKey").WhoseValue.Should().Be("newValue");

        // Verify in database
        var savedProject = await dbContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        savedProject.Should().NotBeNull();
        savedProject!.Name.Should().Be("Updated Name");
    }

    [Fact]
    public async Task UpdateProjectCommandHandler_NonExistentProject_ReturnsFailure()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();
        var handler = new UpdateProjectCommandHandler(dbContext, loggerMock.Object);

        var command = new UpdateProjectCommand
        {
            Request = new UpdateProjectRequest
            {
                Id = "NON-EXISTENT-ID",
                Name = "Updated Name"
            },
            UserId = "test-user"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Project not found");
    }

    [Fact]
    public async Task DeleteProjectCommandHandler_ValidRequest_ReturnsSuccess()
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
                Name = "Project to Delete",
                ProjectPath = "/tmp/test-projects"
            },
            UserId = "test-user"
        };

        var createResult = await createHandler.Handle(createCommand, CancellationToken.None);
        createResult.IsSuccess.Should().BeTrue();

        var projectId = createResult.Value!.Id;

        // Delete project
        var deleteHandler = new DeleteProjectCommandHandler(dbContext, loggerMock.Object);
        var deleteCommand = new DeleteProjectCommand
        {
            ProjectId = projectId,
            UserId = "test-user"
        };

        // Act
        var result = await deleteHandler.Handle(deleteCommand, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();

        // Verify soft delete in database
        var savedProject = await dbContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        savedProject.Should().NotBeNull();
        savedProject!.IsDeleted.Should().BeTrue();
    }

    [Fact]
    public async Task DeleteProjectCommandHandler_NonExistentProject_ReturnsFailure()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();
        var handler = new DeleteProjectCommandHandler(dbContext, loggerMock.Object);

        var command = new DeleteProjectCommand
        {
            ProjectId = "NON-EXISTENT-ID",
            UserId = "test-user"
        };

        // Act
        var result = await handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Project not found");
    }

    [Fact]
    public async Task ArchiveProjectCommandHandler_ValidRequest_ReturnsSuccess()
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
                Name = "Project to Archive",
                ProjectPath = "/tmp/test-projects"
            },
            UserId = "test-user"
        };

        var createResult = await createHandler.Handle(createCommand, CancellationToken.None);
        createResult.IsSuccess.Should().BeTrue();

        var projectId = createResult.Value!.Id;

        // Archive project
        var archiveHandler = new ArchiveProjectCommandHandler(dbContext, loggerMock.Object);
        var archiveCommand = new ArchiveProjectCommand
        {
            ProjectId = projectId,
            UserId = "test-user"
        };

        // Act
        var result = await archiveHandler.Handle(archiveCommand, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Status.Should().Be(ProjectStatusDto.Archived);

        // Verify in database
        var savedProject = await dbContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        savedProject.Should().NotBeNull();
        savedProject!.Status.Should().Be(ProjectStatus.Archived);
    }

    [Fact]
    public async Task RestoreProjectCommandHandler_ValidRequest_ReturnsSuccess()
    {
        // Arrange
        using var dbContext = CreateDbContext();
        await dbContext.Database.EnsureCreatedAsync();

        var loggerMock = new Mock<ILogger>();

        // Create and archive project first
        var createHandler = new CreateProjectCommandHandler(dbContext, loggerMock.Object);
        var createCommand = new CreateProjectCommand
        {
            Request = new CreateProjectRequest
            {
                Name = "Project to Restore",
                ProjectPath = "/tmp/test-projects"
            },
            UserId = "test-user"
        };

        var createResult = await createHandler.Handle(createCommand, CancellationToken.None);
        createResult.IsSuccess.Should().BeTrue();

        var projectId = createResult.Value!.Id;

        // Archive it first
        var archiveHandler = new ArchiveProjectCommandHandler(dbContext, loggerMock.Object);
        await archiveHandler.Handle(new ArchiveProjectCommand { ProjectId = projectId, UserId = "test-user" }, CancellationToken.None);

        // Restore project
        var restoreHandler = new RestoreProjectCommandHandler(dbContext, loggerMock.Object);
        var restoreCommand = new RestoreProjectCommand
        {
            ProjectId = projectId,
            UserId = "test-user"
        };

        // Act
        var result = await restoreHandler.Handle(restoreCommand, CancellationToken.None);

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().NotBeNull();
        result.Value!.Status.Should().Be(ProjectStatusDto.Active);

        // Verify in database
        var savedProject = await dbContext.Projects.FirstOrDefaultAsync(p => p.Id == projectId);
        savedProject.Should().NotBeNull();
        savedProject!.Status.Should().Be(ProjectStatus.Active);
    }
}