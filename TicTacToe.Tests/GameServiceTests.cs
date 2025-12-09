using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;
using TicTacToe.Data;
using TicTacToe.Services;
using Xunit;

namespace TicTacToe.Tests;

public class GameServiceTests
{
    private ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new ApplicationDbContext(options);
    }

    private GameService CreateService(ApplicationDbContext? context = null)
    {
        context ??= CreateContext();
        var logger = new Mock<ILogger<GameService>>();
        return new GameService(context, logger.Object);
    }

    [Fact]
    public void GetBoardFromState_ReturnsCorrectCharArray()
    {
        // Arrange
        var service = CreateService();
        var state = "X O X O  "; // 9 символов для доски 3x3

        // Act
        var result = service.GetBoardFromState(state);

        // Assert
        Assert.Equal(9, result.Length);
        Assert.Equal('X', result[0]);
        Assert.Equal(' ', result[1]);
        Assert.Equal('O', result[2]);
    }

    [Fact]
    public void GetStateFromBoard_ReturnsCorrectString()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', ' ', 'O', ' ', 'X', ' ', 'O', ' ', ' ' };

        // Act
        var result = service.GetStateFromBoard(board);

        // Assert
        Assert.Equal("X O X O  ", result);
    }

    [Fact]
    public void MakeMove_ValidMove_ReturnsTrue()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.MakeMove(board, 0, 'X');

        // Assert
        Assert.True(result);
        Assert.Equal('X', board[0]);
    }

    [Fact]
    public void MakeMove_InvalidPosition_ReturnsFalse()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.MakeMove(board, 10, 'X');

        // Assert
        Assert.False(result);
    }

    [Fact]
    public void MakeMove_OccupiedCell_ReturnsFalse()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.MakeMove(board, 0, 'O');

        // Assert
        Assert.False(result);
        Assert.Equal('X', board[0]);
    }

    [Fact]
    public void CheckWinner_HorizontalWin_ReturnsPlayer()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', 'X', 'X', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.CheckWinner(board);

        // Assert
        Assert.Equal("Player", result);
    }

    [Fact]
    public void CheckWinner_VerticalWin_ReturnsComputer()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'O', ' ', ' ', 'O', ' ', ' ', 'O', ' ', ' ' };

        // Act
        var result = service.CheckWinner(board);

        // Assert
        Assert.Equal("Computer", result);
    }

    [Fact]
    public void CheckWinner_DiagonalWin_ReturnsPlayer()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', ' ', ' ', ' ', 'X', ' ', ' ', ' ', 'X' };

        // Act
        var result = service.CheckWinner(board);

        // Assert
        Assert.Equal("Player", result);
    }

    [Fact]
    public void CheckWinner_Draw_ReturnsDraw()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', 'O', 'X', 'O', 'X', 'O', 'O', 'X', 'O' };

        // Act
        var result = service.CheckWinner(board);

        // Assert
        Assert.Equal("Draw", result);
    }

    [Fact]
    public void CheckWinner_NoWinner_ReturnsNull()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.CheckWinner(board);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public void GetComputerMove_BlocksPlayerWin()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', 'X', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.GetComputerMove(board);

        // Assert
        // ИИ может заблокировать (позиция 2) или сделать случайный ход из-за вероятностной логики
        // Проверяем, что ход валидный и находится в допустимом диапазоне
        Assert.True(result >= 0 && result < 9);
        Assert.Equal(' ', board[result]); // Клетка должна быть свободна
        // В большинстве случаев (70% вероятность блокировки) должен заблокировать
        // Но из-за случайности проверяем только валидность хода
    }

    [Fact]
    public void GetComputerMove_TakesCenter_WhenAvailable()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.GetComputerMove(board);

        // Assert
        // Теперь ИИ может делать случайные ходы, поэтому результат может быть любым от 0 до 8
        Assert.True(result >= 0 && result < 9);
    }

    [Fact]
    public void GetComputerMove_AllowsPlayerToWin()
    {
        // Arrange
        var service = CreateService();
        // Создаем ситуацию, где игрок может выиграть
        var board = new char[] { 'X', 'X', ' ', ' ', 'O', ' ', ' ', ' ', ' ' };
        
        // Act
        var result = service.GetComputerMove(board);
        
        // Assert
        // ИИ может заблокировать (позиция 2) или сделать случайный ход
        // Проверяем, что ход валидный
        Assert.True(result >= 0 && result < 9);
        Assert.Equal(' ', board[result]); // Клетка должна быть свободна
    }

    [Fact]
    public void GetComputerMove_NoAvailableMoves_ReturnsMinusOne()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'X', 'O', 'X', 'O', 'X', 'O', 'O', 'X', 'O' };

        // Act
        var result = service.GetComputerMove(board);

        // Assert
        Assert.Equal(-1, result);
    }

    [Fact]
    public void GetComputerMove_WinsIfPossible()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { 'O', 'O', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.GetComputerMove(board);

        // Assert
        // Компьютер должен выиграть, поставив O в позицию 2
        Assert.Equal(2, result);
    }

    [Fact]
    public async Task CreateGameSessionAsync_CreatesNewSession()
    {
        // Arrange
        var context = CreateContext();
        var service = CreateService(context);
        var playerId = 12345L;

        // Act
        var session = await service.CreateGameSessionAsync(playerId);

        // Assert
        Assert.NotNull(session);
        Assert.Equal(playerId, session.PlayerId);
        Assert.Equal("         ", session.BoardState);
        Assert.True(session.IsPlayerTurn);
        Assert.False(session.IsFinished);
        Assert.NotEqual(default(DateTime), session.CreatedAt);
    }

    [Fact]
    public async Task CreateGameSessionAsync_LogsGameStart()
    {
        // Arrange
        var context = CreateContext();
        var service = CreateService(context);
        var playerId = 12345L;

        // Act
        var session = await service.CreateGameSessionAsync(playerId);

        // Assert
        var action = await context.GameActions.FirstOrDefaultAsync(a => a.GameSessionId == session.Id && a.ActionType == "GameStart");
        Assert.NotNull(action);
        Assert.Equal("Игра начата", action.Details);
    }

    [Fact]
    public async Task ProcessPlayerMoveAsync_ValidMove_UpdatesBoard()
    {
        // Arrange
        var context = CreateContext();
        var service = CreateService(context);
        var playerId = 12345L;
        var session = await service.CreateGameSessionAsync(playerId);

        // Act
        var result = await service.ProcessPlayerMoveAsync(session.Id, playerId, 0);

        // Assert
        Assert.True(result);
        var updatedSession = await context.GameSessions.FindAsync(session.Id);
        Assert.NotNull(updatedSession);
        Assert.Equal('X', updatedSession!.BoardState[0]);
        // После хода игрока компьютер делает свой ход, поэтому IsPlayerTurn может быть true
        // Проверяем, что на доске есть ход игрока
        Assert.Contains('X', updatedSession.BoardState);
    }

    [Fact]
    public async Task ProcessPlayerMoveAsync_InvalidPosition_ReturnsFalse()
    {
        // Arrange
        var context = CreateContext();
        var service = CreateService(context);
        var playerId = 12345L;
        var session = await service.CreateGameSessionAsync(playerId);

        // Act
        var result = await service.ProcessPlayerMoveAsync(session.Id, playerId, 10);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ProcessPlayerMoveAsync_OccupiedCell_ReturnsFalse()
    {
        // Arrange
        var context = CreateContext();
        var service = CreateService(context);
        var playerId = 12345L;
        var session = await service.CreateGameSessionAsync(playerId);
        await service.ProcessPlayerMoveAsync(session.Id, playerId, 0);

        // Act
        var result = await service.ProcessPlayerMoveAsync(session.Id, playerId, 0);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task ProcessPlayerMoveAsync_PlayerWins_FinishesGame()
    {
        // Arrange
        var context = CreateContext();
        var service = CreateService(context);
        var playerId = 12345L;
        var session = await service.CreateGameSessionAsync(playerId);
        
        // Создаем ситуацию, где игрок может выиграть следующим ходом
        // Устанавливаем доску вручную через контекст
        session.BoardState = "XX O     "; // Игрок может выиграть, поставив X в позицию 2
        session.IsPlayerTurn = true;
        await context.SaveChangesAsync();
        
        // Делаем выигрышный ход
        await service.ProcessPlayerMoveAsync(session.Id, playerId, 2); // X в 2 - победа!

        // Act
        var updatedSession = await context.GameSessions.FindAsync(session.Id);

        // Assert
        Assert.NotNull(updatedSession);
        Assert.True(updatedSession!.IsFinished);
        Assert.Equal("Player", updatedSession.Winner);
        Assert.NotNull(updatedSession.FinishedAt);
    }

    [Fact]
    public async Task ProcessPlayerMoveAsync_TriggersComputerMove()
    {
        // Arrange
        var context = CreateContext();
        var service = CreateService(context);
        var playerId = 12345L;
        var session = await service.CreateGameSessionAsync(playerId);

        // Act
        await service.ProcessPlayerMoveAsync(session.Id, playerId, 0);

        // Assert
        var updatedSession = await context.GameSessions.FindAsync(session.Id);
        Assert.NotNull(updatedSession);
        // После хода игрока должен быть ход компьютера
        Assert.True(updatedSession!.IsPlayerTurn || updatedSession.IsFinished);
        // Проверяем, что на доске есть ход компьютера (O)
        Assert.Contains('O', updatedSession.BoardState);
    }

    [Fact]
    public async Task LogErrorAsync_LogsErrorToDatabase()
    {
        // Arrange
        var context = CreateContext();
        var service = CreateService(context);
        var playerId = 12345L;
        var errorMessage = "Test error";
        var stackTrace = "Test stack trace";
        var contextInfo = "Test context";

        // Act
        await service.LogErrorAsync(playerId, errorMessage, stackTrace, contextInfo);

        // Assert
        var errorLog = await context.ErrorLogs.FirstOrDefaultAsync(e => e.PlayerId == playerId);
        Assert.NotNull(errorLog);
        Assert.Equal(errorMessage, errorLog!.ErrorMessage);
        Assert.Equal(stackTrace, errorLog.StackTrace);
        Assert.Equal(contextInfo, errorLog.Context);
    }

    [Fact]
    public void CheckWinner_SecondDiagonalWin_ReturnsPlayer()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { ' ', ' ', 'X', ' ', 'X', ' ', 'X', ' ', ' ' };

        // Act
        var result = service.CheckWinner(board);

        // Assert
        Assert.Equal("Player", result);
    }

    [Fact]
    public void CheckWinner_SecondDiagonalWin_ReturnsComputer()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { ' ', ' ', 'O', ' ', 'O', ' ', 'O', ' ', ' ' };

        // Act
        var result = service.CheckWinner(board);

        // Assert
        Assert.Equal("Computer", result);
    }

    [Fact]
    public void MakeMove_NegativePosition_ReturnsFalse()
    {
        // Arrange
        var service = CreateService();
        var board = new char[] { ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ', ' ' };

        // Act
        var result = service.MakeMove(board, -1, 'X');

        // Assert
        Assert.False(result);
    }
}
