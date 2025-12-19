using Flaggy.Services;
using FluentAssertions;

namespace Flaggy.Tests.Services;

public class PasswordHasherTests
{
    [Fact]
    public void HashPassword_CreatesValidHash()
    {
        // Arrange
        var password = "MySecurePassword123!";

        // Act
        var hash = PasswordHasher.HashPassword(password);

        // Assert
        hash.Should().NotBeNullOrEmpty();
        hash.Should().StartWith("$2a$"); // BCrypt hash starts with $2a$
        hash.Length.Should().Be(60); // BCrypt hash is always 60 characters
    }

    [Fact]
    public void HashPassword_CreatesUniqueHashesForSamePassword()
    {
        // Arrange
        var password = "SamePassword";

        // Act
        var hash1 = PasswordHasher.HashPassword(password);
        var hash2 = PasswordHasher.HashPassword(password);

        // Assert
        hash1.Should().NotBe(hash2); // BCrypt uses salt, so hashes should be different
    }

    [Fact]
    public void VerifyPassword_WithCorrectPassword_ReturnsTrue()
    {
        // Arrange
        var password = "CorrectPassword123";
        var hash = PasswordHasher.HashPassword(password);

        // Act
        var result = PasswordHasher.VerifyPassword(password, hash);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void VerifyPassword_WithIncorrectPassword_ReturnsFalse()
    {
        // Arrange
        var correctPassword = "CorrectPassword";
        var incorrectPassword = "WrongPassword";
        var hash = PasswordHasher.HashPassword(correctPassword);

        // Act
        var result = PasswordHasher.VerifyPassword(incorrectPassword, hash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithEmptyPassword_ReturnsFalse()
    {
        // Arrange
        var hash = PasswordHasher.HashPassword("SomePassword");

        // Act
        var result = PasswordHasher.VerifyPassword("", hash);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithNullHash_ReturnsFalse()
    {
        // Act
        var result = PasswordHasher.VerifyPassword("password", null!);

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void VerifyPassword_WithInvalidHash_ReturnsFalse()
    {
        // Act
        var result = PasswordHasher.VerifyPassword("password", "invalid-hash");

        // Assert
        result.Should().BeFalse();
    }

    [Theory]
    [InlineData("short")]
    [InlineData("VeryLongPasswordWithLotsOfCharacters!@#$%^&*()_+-=[]{}|;:',.<>?/~`1234567890")]
    [InlineData("P@ssw0rd!")]
    [InlineData("simple")]
    public void HashAndVerify_WorksWithVariousPasswordLengths(string password)
    {
        // Arrange
        var hash = PasswordHasher.HashPassword(password);

        // Act
        var result = PasswordHasher.VerifyPassword(password, hash);

        // Assert
        result.Should().BeTrue();
    }

    [Theory]
    [InlineData("Password with spaces")]
    [InlineData("Пароль")]
    [InlineData("密码")]
    [InlineData("パスワード")]
    [InlineData("كلمة السر")]
    public void HashAndVerify_WorksWithSpecialCharactersAndUnicode(string password)
    {
        // Arrange
        var hash = PasswordHasher.HashPassword(password);

        // Act
        var result = PasswordHasher.VerifyPassword(password, hash);

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void HashAndVerify_ConsistencyTest()
    {
        // This test verifies that our hash and verify work together consistently
        var password = "admin";
        var hash = PasswordHasher.HashPassword(password);

        // Act
        var result = PasswordHasher.VerifyPassword(password, hash);

        // Assert
        result.Should().BeTrue();
        hash.Should().StartWith("$2a$"); // BCrypt format
    }
}
