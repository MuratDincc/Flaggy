using Flaggy.Models;
using FluentAssertions;

namespace Flaggy.Tests.Models;

public class UserTests
{
    [Fact]
    public void User_CanBeCreatedWithAllProperties()
    {
        // Arrange & Act
        var user = new User
        {
            Username = "testuser",
            PasswordHash = "hashed-password",
            Email = "test@example.com",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        // Assert
        user.Username.Should().Be("testuser");
        user.PasswordHash.Should().Be("hashed-password");
        user.Email.Should().Be("test@example.com");
        user.CreatedAt.Should().NotBeNull();
        user.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void User_CanBeCreatedWithMinimalProperties()
    {
        // Arrange & Act
        var user = new User
        {
            Username = "minimaluser",
            PasswordHash = "hashed-password"
        };

        // Assert
        user.Username.Should().Be("minimaluser");
        user.PasswordHash.Should().Be("hashed-password");
        user.Email.Should().BeNull();
        user.CreatedAt.Should().BeNull();
        user.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void User_DefaultValues()
    {
        // Arrange & Act
        var user = new User { Username = "defaultuser", PasswordHash = "defaulthash" };

        // Assert
        user.Username.Should().Be("defaultuser");
        user.PasswordHash.Should().Be("defaulthash");
        user.Email.Should().BeNull();
        user.CreatedAt.Should().BeNull();
        user.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void User_SupportsNullableEmail()
    {
        // Arrange & Act
        var user = new User
        {
            Username = "noemail",
            PasswordHash = "hash",
            Email = null
        };

        // Assert
        user.Email.Should().BeNull();
    }

    [Fact]
    public void User_PropertiesAreMutable()
    {
        // Arrange
        var user = new User
        {
            Username = "mutableuser",
            PasswordHash = "oldhash",
            Email = "old@example.com"
        };

        // Act
        user.PasswordHash = "newhash";
        user.Email = "new@example.com";
        user.UpdatedAt = DateTime.UtcNow;

        // Assert
        user.PasswordHash.Should().Be("newhash");
        user.Email.Should().Be("new@example.com");
        user.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void User_SupportsVariousEmailFormats()
    {
        // Arrange
        var emails = new[]
        {
            "user@example.com",
            "user.name@example.com",
            "user+tag@example.co.uk",
            "user_name@sub.example.com"
        };

        foreach (var email in emails)
        {
            // Act
            var user = new User
            {
                Username = "testuser",
                PasswordHash = "hash",
                Email = email
            };

            // Assert
            user.Email.Should().Be(email);
        }
    }

    [Fact]
    public void User_SupportsLongPasswordHash()
    {
        // BCrypt hashes are 60 characters
        var longHash = "$2a$11$N9qo8uLOickgx2ZMRZoMye7dARzu/ijZy7f5pLB8C9CKZ3POCJo5u";

        // Act
        var user = new User
        {
            Username = "testuser",
            PasswordHash = longHash
        };

        // Assert
        user.PasswordHash.Should().Be(longHash);
        user.PasswordHash.Length.Should().Be(60);
    }
}
