using TicTacToe.Services;
using Xunit;

namespace TicTacToe.Tests;

public class PromoCodeServiceTests
{
    [Fact]
    public void GeneratePromoCode_ReturnsFiveCharacters()
    {
        // Arrange
        var service = new PromoCodeService();

        // Act
        var result = service.GeneratePromoCode();

        // Assert
        Assert.Equal(5, result.Length);
    }

    [Fact]
    public void GeneratePromoCode_ReturnsValidCharacters()
    {
        // Arrange
        var service = new PromoCodeService();
        const string validChars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        // Act
        var result = service.GeneratePromoCode();

        // Assert
        Assert.All(result, c => Assert.Contains(c, validChars));
    }

    [Fact]
    public void GeneratePromoCode_GeneratesUniqueCodes()
    {
        // Arrange
        var service = new PromoCodeService();
        var codes = new HashSet<string>();

        // Act
        for (int i = 0; i < 100; i++)
        {
            codes.Add(service.GeneratePromoCode());
        }

        // Assert
        // С высокой вероятностью все коды должны быть уникальными
        Assert.True(codes.Count > 90);
    }

    [Fact]
    public void GeneratePromoCode_ExcludesSimilarCharacters()
    {
        // Arrange
        var service = new PromoCodeService();
        const string excludedChars = "01IO";

        // Act
        for (int i = 0; i < 100; i++)
        {
            var code = service.GeneratePromoCode();

            // Assert
            Assert.DoesNotContain(code, c => excludedChars.Contains(c));
        }
    }

    [Fact]
    public void GeneratePromoCode_AlwaysUppercase()
    {
        // Arrange
        var service = new PromoCodeService();

        // Act
        for (int i = 0; i < 100; i++)
        {
            var code = service.GeneratePromoCode();

            // Assert
            Assert.Equal(code, code.ToUpperInvariant());
        }
    }

    [Fact]
    public void GeneratePromoCode_ContainsOnlyAlphanumeric()
    {
        // Arrange
        var service = new PromoCodeService();

        // Act
        for (int i = 0; i < 100; i++)
        {
            var code = service.GeneratePromoCode();

            // Assert
            Assert.All(code, c => Assert.True(char.IsLetterOrDigit(c)));
        }
    }
}
