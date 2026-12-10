using CalvertKS700.Application.Common.Interfaces;
using FluentAssertions;
using Xunit;

namespace CalvertKS700.Tests.Application.Common;

/// <summary>
/// Tests for Result wrapper
/// </summary>
public sealed class ResultTests
{
    [Fact]
    public void Result_Success_CreatesSuccessResult()
    {
        // Act
        var result = Result.Success();

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Error.Should().BeNull();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Result_Failure_WithSingleError_CreatesFailureResult()
    {
        // Act
        var result = Result.Failure("Something went wrong");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be("Something went wrong");
        result.Errors.Should().ContainSingle(e => e == "Something went wrong");
    }

    [Fact]
    public void Result_Failure_WithMultipleErrors_CreatesFailureResult()
    {
        // Act
        var result = Result.Failure(new[] { "Error 1", "Error 2", "Error 3" });

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().BeNull(); // Error is null when multiple errors
        result.Errors.Should().HaveCount(3);
        result.Errors.Should().BeEquivalentTo(new[] { "Error 1", "Error 2", "Error 3" });
    }

    [Fact]
    public void ResultT_Success_CreatesSuccessResultWithValue()
    {
        // Act
        var result = Result<string>.Success("test value");

        // Assert
        result.IsSuccess.Should().BeTrue();
        result.Value.Should().Be("test value");
        result.Error.Should().BeNull();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ResultT_Failure_WithSingleError_CreatesFailureResult()
    {
        // Act
        var result = Result<int>.Failure("Failed to parse");

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Value.Should().Be(default);
        result.Error.Should().Be("Failed to parse");
        result.Errors.Should().ContainSingle(e => e == "Failed to parse");
    }

    [Fact]
    public void ResultT_Failure_WithMultipleErrors_CreatesFailureResult()
    {
        // Act
        var result = Result<double>.Failure(new[] { "Error 1", "Error 2" });

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Value.Should().Be(default);
        result.Error.Should().BeNull();
        result.Errors.Should().HaveCount(2);
    }

    [Fact]
    public void ResultT_ExplicitCreation_WorksCorrectly()
    {
        // Arrange & Act
        var successResult = Result<string>.Success("success value");
        var failureResult = Result<int>.Failure("error");

        // Assert
        successResult.IsSuccess.Should().BeTrue();
        successResult.Value.Should().Be("success value");

        failureResult.IsSuccess.Should().BeFalse();
        failureResult.Error.Should().Be("error");
    }
}