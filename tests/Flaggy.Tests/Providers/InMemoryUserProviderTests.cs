using Flaggy.Models;
using Flaggy.Providers;
using Flaggy.Services;
using FluentAssertions;

namespace Flaggy.Tests.Providers;

public class InMemoryUserProviderTests : IDisposable
{
    private readonly InMemoryUserProvider _provider;
    private readonly string _testFilePath;

    public InMemoryUserProviderTests()
    {
        _testFilePath = Path.Combine(Path.GetTempPath(), $"flaggy-users-test-{Guid.NewGuid()}.json");
        _provider = new InMemoryUserProvider(_testFilePath);
    }

    public void Dispose()
    {
        if (File.Exists(_testFilePath))
        {
            File.Delete(_testFilePath);
        }
    }

    [Fact]
    public async Task CreateUserAsync_WhenUserIsNew_ReturnsTrue()
    {
        // Arrange
        var user = new User
        {
            Username = "testuser",
            PasswordHash = PasswordHasher.HashPassword("password123"),
            Email = "test@example.com"
        };

        // Act
        var result = await _provider.CreateUserAsync(user);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task CreateUserAsync_WhenUserExists_ReturnsFalse()
    {
        // Arrange
        var user = new User
        {
            Username = "duplicate",
            PasswordHash = PasswordHasher.HashPassword("password123")
        };
        await _provider.CreateUserAsync(user);

        // Act
        var result = await _provider.CreateUserAsync(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreateUserAsync_WhenUserIsNull_ReturnsFalse()
    {
        // Act
        var result = await _provider.CreateUserAsync(null!);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task GetUserAsync_WhenUserExists_ReturnsUser()
    {
        // Arrange
        var user = new User
        {
            Username = "existinguser",
            PasswordHash = PasswordHasher.HashPassword("password123"),
            Email = "existing@example.com"
        };
        await _provider.CreateUserAsync(user);

        // Act
        var result = await _provider.GetUserAsync("existinguser");

        // Assert
        result.Should().NotBeNull();
        result!.Username.Should().Be("existinguser");
        result.Email.Should().Be("existing@example.com");
    }

    [Fact]
    public async Task GetUserAsync_WhenUserDoesNotExist_ReturnsNull()
    {
        // Act
        var result = await _provider.GetUserAsync("non-existent");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetAllUsersAsync_ReturnsAllUsers()
    {
        // Arrange
        await _provider.CreateUserAsync(new User { Username = "user1", PasswordHash = "hash1" });
        await _provider.CreateUserAsync(new User { Username = "user2", PasswordHash = "hash2" });
        await _provider.CreateUserAsync(new User { Username = "user3", PasswordHash = "hash3" });

        // Act
        var result = await _provider.GetAllUsersAsync();

        // Assert
        // Default admin user + 3 created users = 4 total
        result.Should().HaveCount(4);
        result.Should().Contain(u => u.Username == "admin");
        result.Should().Contain(u => u.Username == "user1");
        result.Should().Contain(u => u.Username == "user2");
        result.Should().Contain(u => u.Username == "user3");
    }

    [Fact]
    public async Task GetAllUsersAsync_WhenNoAdditionalUsers_ReturnsOnlyDefaultAdmin()
    {
        // Act
        var result = await _provider.GetAllUsersAsync();

        // Assert
        // Default admin user is always present
        result.Should().HaveCount(1);
        result.Should().ContainSingle(u => u.Username == "admin");
    }

    [Fact]
    public async Task UpdateUserAsync_WhenUserExists_ReturnsTrue()
    {
        // Arrange
        var user = new User
        {
            Username = "updateuser",
            PasswordHash = PasswordHasher.HashPassword("oldpass"),
            Email = "old@example.com"
        };
        await _provider.CreateUserAsync(user);

        user.PasswordHash = PasswordHasher.HashPassword("newpass");
        user.Email = "new@example.com";

        // Act
        var result = await _provider.UpdateUserAsync(user);

        // Assert
        result.Should().BeTrue();
        var updated = await _provider.GetUserAsync("updateuser");
        updated!.Email.Should().Be("new@example.com");
        PasswordHasher.VerifyPassword("newpass", updated.PasswordHash).Should().BeTrue();
    }

    [Fact]
    public async Task UpdateUserAsync_WhenUserDoesNotExist_ReturnsFalse()
    {
        // Arrange
        var user = new User { Username = "non-existent", PasswordHash = "hash" };

        // Act
        var result = await _provider.UpdateUserAsync(user);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task UpdateUserAsync_WhenUserIsNull_ReturnsFalse()
    {
        // Act
        var result = await _provider.UpdateUserAsync(null!);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteUserAsync_WhenUserExists_ReturnsTrue()
    {
        // Arrange
        var user = new User { Username = "deleteuser", PasswordHash = "hash" };
        await _provider.CreateUserAsync(user);

        // Act
        var result = await _provider.DeleteUserAsync("deleteuser");

        // Assert
        result.Should().BeTrue();
        var deleted = await _provider.GetUserAsync("deleteuser");
        deleted.Should().BeNull();
    }

    [Fact]
    public async Task DeleteUserAsync_WhenUserDoesNotExist_ReturnsFalse()
    {
        // Act
        var result = await _provider.DeleteUserAsync("non-existent");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task UserExistsAsync_WhenUserExists_ReturnsTrue()
    {
        // Arrange
        var user = new User { Username = "existinguser", PasswordHash = "hash" };
        await _provider.CreateUserAsync(user);

        // Act
        var result = await _provider.UserExistsAsync("existinguser");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public async Task UserExistsAsync_WhenUserDoesNotExist_ReturnsFalse()
    {
        // Act
        var result = await _provider.UserExistsAsync("non-existent");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public async Task CreateUserAsync_SetsCreatedAndUpdatedDates()
    {
        // Arrange
        var user = new User { Username = "dateuser", PasswordHash = "hash" };

        // Act
        await _provider.CreateUserAsync(user);
        var result = await _provider.GetUserAsync("dateuser");

        // Assert
        result!.CreatedAt.Should().NotBeNull();
        result.UpdatedAt.Should().NotBeNull();
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task UpdateUserAsync_UpdatesUpdatedDate()
    {
        // Arrange
        var user = new User { Username = "updatedate", PasswordHash = "hash" };
        await _provider.CreateUserAsync(user);
        var created = await _provider.GetUserAsync("updatedate");
        var originalUpdatedAt = created!.UpdatedAt;

        await Task.Delay(10); // Small delay to ensure different timestamp

        user.Email = "updated@example.com";

        // Act
        await _provider.UpdateUserAsync(user);
        var updated = await _provider.GetUserAsync("updatedate");

        // Assert
        updated!.UpdatedAt.Should().BeAfter(originalUpdatedAt!.Value);
    }
}
