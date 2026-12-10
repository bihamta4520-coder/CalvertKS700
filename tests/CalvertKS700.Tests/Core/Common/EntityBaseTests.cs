using System;
using CalvertKS700.Core.Common;
using FluentAssertions;
using Xunit;

namespace CalvertKS700.Tests.Core.Common;

public sealed class EntityBaseTests
{
    private sealed record TestEntity : EntityBase<TestEntity>
    {
        public string Name { get; init; } = string.Empty;

        public TestEntity WithModificationPublic(string modifiedBy) => WithModification(modifiedBy);
        public TestEntity WithDeletionPublic(string deletedBy) => WithDeletion(deletedBy);
    }

    [Fact]
    public void NewEntity_HasValidULID()
    {
        // Arrange & Act
        var entity = new TestEntity { Name = "Test" };

        // Assert
        entity.Id.Should().NotBeNullOrEmpty();
        entity.Id.Should().HaveLength(26); // ULID standard length
        Ulid.TryParse(entity.Id, out _).Should().BeTrue("ULID must be parseable");
    }

    [Fact]
    public void NewEntity_HasCreationTimestamp()
    {
        // Arrange
        var before = DateTime.UtcNow.AddSeconds(-1);

        // Act
        var entity = new TestEntity { Name = "Test" };
        var after = DateTime.UtcNow.AddSeconds(1);

        // Assert
        entity.CreatedAt.Should().BeOnOrAfter(before);
        entity.CreatedAt.Should().BeOnOrBefore(after);
    }

    [Fact]
    public void NewEntity_HasDefaultCreatedBy()
    {
        // Act
        var entity = new TestEntity { Name = "Test" };

        // Assert
        entity.CreatedBy.Should().Be("System");
    }

    [Fact]
    public void NewEntity_IsNotDeleted()
    {
        // Act
        var entity = new TestEntity { Name = "Test" };

        // Assert
        entity.IsDeleted.Should().BeFalse();
    }

    [Fact]
    public void WithModification_ReturnsNewEntityWithUpdatedTimestamp()
    {
        // Arrange
        var original = new TestEntity { Name = "Original" };
        var originalCreatedAt = original.CreatedAt;

        // Act
        var modified = original.WithModificationPublic("TestUser");

        // Assert
        modified.Should().NotBeSameAs(original);
        modified.Id.Should().Be(original.Id); // ID preserved
        modified.CreatedAt.Should().Be(originalCreatedAt); // CreatedAt preserved
        modified.ModifiedAt.Should().NotBeNull();
        modified.ModifiedAt.Should().BeAfter(originalCreatedAt);
        modified.ModifiedBy.Should().Be("TestUser");
        modified.Name.Should().Be("Original"); // Other properties preserved
    }

    [Fact]
    public void WithDeletion_ReturnsSoftDeletedEntity()
    {
        // Arrange
        var original = new TestEntity { Name = "ToDelete" };

        // Act
        var deleted = original.WithDeletionPublic("Admin");

        // Assert
        deleted.Should().NotBeSameAs(original);
        deleted.Id.Should().Be(original.Id);
        deleted.IsDeleted.Should().BeTrue();
        deleted.ModifiedAt.Should().NotBeNull();
        deleted.ModifiedBy.Should().Be("Admin");
    }
}

public sealed class VersionedEntityBaseTests
{
    private sealed record TestVersionedEntity : VersionedEntityBase<TestVersionedEntity>
    {
        public string Value { get; init; } = string.Empty;

        public TestVersionedEntity WithVersionIncrementPublic(string modifiedBy) => WithVersionIncrement(modifiedBy);
    }

    [Fact]
    public void NewVersionedEntity_HasVersionOne()
    {
        // Act
        var entity = new TestVersionedEntity { Value = "Test" };

        // Assert
        entity.Version.Should().Be(1);
    }

    [Fact]
    public void WithVersionIncrement_IncrementsVersion()
    {
        // Arrange
        var original = new TestVersionedEntity { Value = "Original" };

        // Act
        var v2 = original.WithVersionIncrementPublic("User1");
        var v3 = v2.WithVersionIncrementPublic("User2");

        // Assert
        v2.Version.Should().Be(2);
        v2.Id.Should().Be(original.Id);
        v2.Value.Should().Be("Original");

        v3.Version.Should().Be(3);
        v3.Id.Should().Be(original.Id);
    }

    [Fact]
    public void WithVersionIncrement_UpdatesModifiedTracking()
    {
        // Arrange
        var original = new TestVersionedEntity { Value = "Test" };
        var originalModifiedAt = original.ModifiedAt;

        // Act
        var incremented = original.WithVersionIncrementPublic("Modifier");

        // Assert
        incremented.ModifiedAt.Should().NotBeNull();
        incremented.ModifiedAt.Should().BeAfter(original.CreatedAt);
        incremented.ModifiedBy.Should().Be("Modifier");
    }
}