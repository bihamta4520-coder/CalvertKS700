using System.ComponentModel.DataAnnotations;
using CalvertKS700.Application.DTOs;
using CalvertKS700.Application.UseCases.Import;
using FluentAssertions;
using Xunit;

namespace CalvertKS700.Tests.Application.DTOs;

/// <summary>
/// Tests for Import DTOs and mapping
/// </summary>
public sealed class ImportDtosTests
{
    [Fact]
    public void PreImportAnalysisRequest_ValidData_PassesValidation()
    {
        // Arrange
        var request = new PreImportAnalysisRequest
        {
            FilePath = "/path/to/file.csv",
            Encoding = "UTF-8",
            Delimiter = ',',
            HasHeader = true,
            MaxSampleRows = 1000
        };

        // Act
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(request, context, results, true);

        // Assert
        isValid.Should().BeTrue();
        results.Should().BeEmpty();
    }

    [Fact]
    public void PreImportAnalysisRequest_MissingFilePath_FailsValidation()
    {
        // Arrange
        var request = new PreImportAnalysisRequest
        {
            FilePath = string.Empty
        };

        // Act
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(request, context, results, true);

        // Assert
        isValid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains("FilePath"));
    }

    [Fact]
    public void PreImportAnalysisRequest_FilePathTooLong_FailsValidation()
    {
        // Arrange
        var request = new PreImportAnalysisRequest
        {
            FilePath = new string('a', 501)
        };

        // Act
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(request, context, results, true);

        // Assert
        isValid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains("FilePath"));
    }

    [Fact]
    public void ImportRequest_ValidData_PassesValidation()
    {
        // Arrange
        var request = new ImportRequest
        {
            FilePath = "/path/to/file.csv",
            SurveyId = "SURV-001",
            ColumnMapping = new ColumnMappingDto
            {
                XColumn = "X",
                YColumn = "Y",
                ZColumn = "Z",
                IntensityColumn = "Intensity"
            },
            CoordinateSystem = new CoordinateSystemDto
            {
                Type = "Cartesian",
                Unit = "mm"
            }
        };

        // Act
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(request, context, results, true);

        // Assert
        isValid.Should().BeTrue();
        results.Should().BeEmpty();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ImportRequest_MissingFilePath_FailsValidation(string filePath)
    {
        // Arrange
        var request = new ImportRequest
        {
            FilePath = filePath,
            SurveyId = "SURV-001",
            ColumnMapping = new ColumnMappingDto
            {
                XColumn = "X",
                YColumn = "Y",
                ZColumn = "Z",
                IntensityColumn = "Intensity"
            }
        };

        // Act
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(request, context, results, true);

        // Assert
        isValid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains("FilePath"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void ImportRequest_MissingSurveyId_FailsValidation(string surveyId)
    {
        // Arrange
        var request = new ImportRequest
        {
            FilePath = "/path/to/file.csv",
            SurveyId = surveyId,
            ColumnMapping = new ColumnMappingDto
            {
                XColumn = "X",
                YColumn = "Y",
                ZColumn = "Z",
                IntensityColumn = "Intensity"
            }
        };

        // Act
        var context = new ValidationContext(request);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(request, context, results, true);

        // Assert
        isValid.Should().BeFalse();
        results.Should().Contain(r => r.MemberNames.Contains("SurveyId"));
    }

    [Fact]
    public void ColumnMappingDto_RequiredFields_PassesValidation()
    {
        // Arrange
        var dto = new ColumnMappingDto
        {
            XColumn = "X",
            YColumn = "Y",
            ZColumn = "Z",
            IntensityColumn = "Intensity",
            QualityColumn = "Quality",
            AdditionalColumns = new Dictionary<string, string> { ["Note"] = "Comments" }
        };

        // Act
        var context = new ValidationContext(dto);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(dto, context, results, true);

        // Assert
        isValid.Should().BeTrue();
        results.Should().BeEmpty();
    }

    [Theory]
    [InlineData("X", "Y", "Z", "")]
    [InlineData("X", "Y", "", "Intensity")]
    [InlineData("X", "", "Z", "Intensity")]
    [InlineData("", "Y", "Z", "Intensity")]
    public void ColumnMappingDto_MissingRequiredFields_FailsValidation(string xCol, string yCol, string zCol, string intensityCol)
    {
        // Arrange
        var dto = new ColumnMappingDto
        {
            XColumn = xCol,
            YColumn = yCol,
            ZColumn = zCol,
            IntensityColumn = intensityCol
        };

        // Act
        var context = new ValidationContext(dto);
        var results = new List<ValidationResult>();
        var isValid = Validator.TryValidateObject(dto, context, results, true);

        // Assert
        isValid.Should().BeFalse();
    }

    [Fact]
    public void CoordinateSystemDto_Defaults_AreSetCorrectly()
    {
        // Arrange & Act
        var dto = new CoordinateSystemDto();

        // Assert
        dto.Type.Should().Be("Cartesian");
        dto.Unit.Should().Be("mm");
        dto.ScaleFactor.Should().Be(1.0);
        dto.OriginX.Should().Be(0);
        dto.OriginY.Should().Be(0);
        dto.OriginZ.Should().Be(0);
        dto.RotationX.Should().Be(0);
        dto.RotationY.Should().Be(0);
        dto.RotationZ.Should().Be(0);
    }

    [Fact]
    public void ValidationMessageDto_CanBeCreatedWithAllProperties()
    {
        // Arrange & Act
        var dto = new ValidationMessageDto
        {
            Severity = ValidationSeverityDto.Error,
            Code = "MISSING_COLUMN",
            Message = "Required column 'X' not found",
            RowIndex = 5,
            ColumnName = "X"
        };

        // Assert
        dto.Severity.Should().Be(ValidationSeverityDto.Error);
        dto.Code.Should().Be("MISSING_COLUMN");
        dto.Message.Should().Be("Required column 'X' not found");
        dto.RowIndex.Should().Be(5);
        dto.ColumnName.Should().Be("X");
    }

    [Fact]
    public void ValidationSeverityDto_HasCorrectValues()
    {
        // Assert
        ((int)ValidationSeverityDto.Info).Should().Be(0);
        ((int)ValidationSeverityDto.Warning).Should().Be(1);
        ((int)ValidationSeverityDto.Error).Should().Be(2);
    }

    [Fact]
    public void ImportStatusDto_HasCorrectValues()
    {
        // Assert
        ((int)ImportStatusDto.Pending).Should().Be(0);
        ((int)ImportStatusDto.Success).Should().Be(1);
        ((int)ImportStatusDto.Failed).Should().Be(2);
        ((int)ImportStatusDto.Cancelled).Should().Be(3);
        ((int)ImportStatusDto.PartialSuccess).Should().Be(4);
    }

    [Fact]
    public void MissingReasonDto_HasCorrectValues()
    {
        // Assert
        ((int)MissingReasonDto.Unknown).Should().Be(0);
        ((int)MissingReasonDto.NotAcquired).Should().Be(1);
        ((int)MissingReasonDto.AcquisitionError).Should().Be(2);
        ((int)MissingReasonDto.FilteredOut).Should().Be(3);
        ((int)MissingReasonDto.OutlierRemoved).Should().Be(4);
        ((int)MissingReasonDto.UserExcluded).Should().Be(5);
    }
}