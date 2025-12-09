using TicTacToe.Services;
using Xunit;

namespace TicTacToe.Tests;

public class ImageGenerationServiceTests
{
    private ImageGenerationService CreateService()
    {
        return new ImageGenerationService();
    }

    [Fact]
    public async Task GenerateWelcomeImageAsync_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();

        // Act
        var stream = await service.GenerateWelcomeImageAsync();

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateWinImageAsync_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var promoCode = "ABC12";

        // Act
        var stream = await service.GenerateWinImageAsync(promoCode);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateLoseImageAsync_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();

        // Act
        var stream = await service.GenerateLoseImageAsync();

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateDrawImageAsync_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();

        // Act
        var stream = await service.GenerateDrawImageAsync();

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateStatsImageAsync_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var gamesPlayed = 10;
        var wins = 7;
        var losses = 3;
        var promoCodes = 7;
        var winRate = 70.0;

        // Act
        var stream = await service.GenerateStatsImageAsync(gamesPlayed, wins, losses, promoCodes, winRate);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateErrorImageAsync_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var errorType = "error";

        // Act
        var stream = await service.GenerateErrorImageAsync(errorType);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateBoardImageAsync_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', 'O', ' ', ' ', 'X', ' ', 'O', ' ', ' ' };

        // Act
        var stream = await service.GenerateBoardImageAsync(board);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateBoardImageAsync_EmptyBoard_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var stream = await service.GenerateBoardImageAsync(board);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateBoardImageAsync_FullBoard_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', 'O', 'X', 'O', 'X', 'O', 'O', 'X', 'O' };

        // Act
        var stream = await service.GenerateBoardImageAsync(board);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateWinImageAsync_WithLongPromoCode_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var promoCode = "ABCDE";

        // Act
        var stream = await service.GenerateWinImageAsync(promoCode);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateErrorImageAsync_WithWarningType_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var errorType = "warning";

        // Act
        var stream = await service.GenerateErrorImageAsync(errorType);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateStatsImageAsync_WithZeroValues_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var gamesPlayed = 0;
        var wins = 0;
        var losses = 0;
        var promoCodes = 0;
        var winRate = 0.0;

        // Act
        var stream = await service.GenerateStatsImageAsync(gamesPlayed, wins, losses, promoCodes, winRate);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task GenerateStatsImageAsync_WithHighValues_ReturnsValidStream()
    {
        // Arrange
        var service = CreateService();
        var gamesPlayed = 1000;
        var wins = 750;
        var losses = 250;
        var promoCodes = 750;
        var winRate = 75.0;

        // Act
        var stream = await service.GenerateStatsImageAsync(gamesPlayed, wins, losses, promoCodes, winRate);

        // Assert
        Assert.NotNull(stream);
        Assert.True(stream.Length > 0);
        Assert.True(stream.CanRead);
    }

    [Fact]
    public async Task AllImageGenerationMethods_ReturnPNGFormat()
    {
        // Arrange
        var service = CreateService();
        var methods = new List<Func<Task<Stream>>>
        {
            () => service.GenerateWelcomeImageAsync(),
            () => service.GenerateWinImageAsync("TEST1"),
            () => service.GenerateLoseImageAsync(),
            () => service.GenerateDrawImageAsync(),
            () => service.GenerateStatsImageAsync(10, 5, 5, 5, 50.0),
            () => service.GenerateErrorImageAsync("error"),
            () => service.GenerateBoardImageAsync(new char[] { 'X', 'O', ' ', ' ', 'X', ' ', 'O', ' ', ' ' })
        };

        // Act & Assert
        foreach (var method in methods)
        {
            var stream = await method();
            Assert.NotNull(stream);
            Assert.True(stream.Length > 0);
            
            // Проверяем, что это PNG (PNG файлы начинаются с байтов 0x89 0x50 0x4E 0x47)
            stream.Position = 0;
            var buffer = new byte[4];
            var bytesRead = await stream.ReadAsync(buffer, 0, 4);
            Assert.Equal(4, bytesRead);
            Assert.Equal(0x89, buffer[0]);
            Assert.Equal(0x50, buffer[1]);
            Assert.Equal(0x4E, buffer[2]);
            Assert.Equal(0x47, buffer[3]);
            stream.Dispose();
        }
    }
}

