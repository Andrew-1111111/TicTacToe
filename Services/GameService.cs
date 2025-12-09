using TicTacToe.Data;
using TicTacToe.Models;

namespace TicTacToe.Services;

public class GameService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<GameService> _logger;

    public GameService(ApplicationDbContext context, ILogger<GameService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public char[] GetBoardFromState(string boardState)
    {
        return boardState.ToCharArray();
    }

    public string GetStateFromBoard(char[] board)
    {
        return new string(board);
    }

    public bool MakeMove(char[] board, int position, char symbol)
    {
        if (position < 0 || position >= 9 || board[position] != ' ')
        {
            return false;
        }

        board[position] = symbol;
        return true;
    }

    public string? CheckWinner(char[] board)
    {
        // Проверка строк
        for (int i = 0; i < 3; i++)
        {
            if (board[i * 3] != ' ' && board[i * 3] == board[i * 3 + 1] && board[i * 3 + 1] == board[i * 3 + 2])
            {
                return board[i * 3] == 'X' ? "Player" : "Computer";
            }
        }

        // Проверка столбцов
        for (int i = 0; i < 3; i++)
        {
            if (board[i] != ' ' && board[i] == board[i + 3] && board[i + 3] == board[i + 6])
            {
                return board[i] == 'X' ? "Player" : "Computer";
            }
        }

        // Проверка диагоналей
        if (board[0] != ' ' && board[0] == board[4] && board[4] == board[8])
        {
            return board[0] == 'X' ? "Player" : "Computer";
        }

        if (board[2] != ' ' && board[2] == board[4] && board[4] == board[6])
        {
            return board[2] == 'X' ? "Player" : "Computer";
        }

        // Проверка на ничью
        if (!board.Contains(' '))
        {
            return "Draw";
        }

        return null;
    }

    public int GetComputerMove(char[] board)
    {
        var random = new Random();
        var availableMoves = new List<int>();
        for (int i = 0; i < 9; i++)
        {
            if (board[i] == ' ')
            {
                availableMoves.Add(i);
            }
        }

        if (availableMoves.Count == 0)
        {
            return -1;
        }

        // С вероятностью 40% делаем случайный ход (чтобы игрок мог выиграть)
        if (random.Next(100) < 40)
        {
            return availableMoves[random.Next(availableMoves.Count)];
        }

        // С вероятностью 60% используем оптимальную стратегию
        // Сначала проверяем, можем ли мы выиграть
        for (int i = 0; i < 9; i++)
        {
            if (board[i] == ' ')
            {
                board[i] = 'O';
                if (CheckWinner(board) == "Computer")
                {
                    board[i] = ' ';
                    return i;
                }
                board[i] = ' ';
            }
        }

        // Затем блокируем ход игрока (но не всегда)
        // С вероятностью 70% блокируем, иначе делаем случайный ход
        if (random.Next(100) < 70)
        {
            for (int i = 0; i < 9; i++)
            {
                if (board[i] == ' ')
                {
                    board[i] = 'X';
                    if (CheckWinner(board) == "Player")
                    {
                        board[i] = ' ';
                        return i;
                    }
                    board[i] = ' ';
                }
            }
        }

        // Если центр свободен, занимаем его (но не всегда)
        if (board[4] == ' ' && random.Next(100) < 60)
        {
            return 4;
        }

        // Иначе выбираем случайную свободную клетку
        return availableMoves[random.Next(availableMoves.Count)];
    }

    public async Task<GameSession> CreateGameSessionAsync(long playerId)
    {
        var session = new GameSession
        {
            PlayerId = playerId,
            BoardState = "         ",
            IsPlayerTurn = true,
            IsFinished = false,
            CreatedAt = DateTime.UtcNow
        };

        _context.GameSessions.Add(session);
        await _context.SaveChangesAsync();

        // Логируем начало игры
        await LogActionAsync(session.Id, playerId, "GameStart", null, null, "Игра начата");

        return session;
    }

    public async Task<bool> ProcessPlayerMoveAsync(long sessionId, long playerId, int position)
    {
        var session = await _context.GameSessions.FindAsync(sessionId);
        if (session == null || session.IsFinished || !session.IsPlayerTurn)
        {
            return false;
        }

        var board = GetBoardFromState(session.BoardState);

        if (!MakeMove(board, position, 'X'))
        {
            return false;
        }

        session.BoardState = GetStateFromBoard(board);
        session.IsPlayerTurn = false;

        // Логируем ход игрока
        await LogActionAsync(sessionId, playerId, "Move", position, "X", "Ход игрока");

        var winner = CheckWinner(board);
        if (winner != null)
        {
            session.IsFinished = true;
            session.Winner = winner;
            session.FinishedAt = DateTime.UtcNow;

            await LogActionAsync(sessionId, playerId, "GameEnd", null, null, $"Игра завершена. Победитель: {winner}");

            // Обновляем статистику игрока
            var player = await _context.Players.FindAsync(playerId);
            if (player != null)
            {
                player.GamesPlayed++;
                if (winner == "Player")
                {
                    player.Wins++;
                }
                else if (winner == "Computer")
                {
                    player.Losses++;
                }
                player.LastPlayedAt = DateTime.UtcNow;
            }
        }

        await _context.SaveChangesAsync();

        // Если игра не закончилась, делаем ход компьютера
        if (!session.IsFinished)
        {
            await ProcessComputerMoveAsync(sessionId);
        }

        return true;
    }

    private async Task ProcessComputerMoveAsync(long sessionId)
    {
        var session = await _context.GameSessions.FindAsync(sessionId);
        if (session == null || session.IsFinished)
        {
            return;
        }

        var board = GetBoardFromState(session.BoardState);
        int computerMove = GetComputerMove(board);

        if (computerMove >= 0)
        {
            MakeMove(board, computerMove, 'O');
            session.BoardState = GetStateFromBoard(board);
            session.IsPlayerTurn = true;

            // Логируем ход компьютера
            await LogActionAsync(sessionId, null, "Move", computerMove, "O", "Ход компьютера");

            var winner = CheckWinner(board);
            if (winner != null)
            {
                session.IsFinished = true;
                session.Winner = winner;
                session.FinishedAt = DateTime.UtcNow;

                await LogActionAsync(sessionId, session.PlayerId, "GameEnd", null, null, $"Игра завершена. Победитель: {winner}");

                // Обновляем статистику игрока
                var player = await _context.Players.FindAsync(session.PlayerId);
                if (player != null)
                {
                    player.GamesPlayed++;
                    if (winner == "Player")
                    {
                        player.Wins++;
                    }
                    else if (winner == "Computer")
                    {
                        player.Losses++;
                    }
                    player.LastPlayedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();
        }
    }

    private async Task LogActionAsync(long sessionId, long? playerId, string actionType, int? position, string? symbol, string? details)
    {
        try
        {
            var action = new GameAction
            {
                GameSessionId = sessionId,
                PlayerId = playerId,
                ActionType = actionType,
                Position = position,
                Symbol = symbol,
                Details = details,
                Timestamp = DateTime.UtcNow
            };

            _context.GameActions.Add(action);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при логировании действия игры");
        }
    }

    public async Task LogErrorAsync(long? playerId, string errorMessage, string? stackTrace, string? context)
    {
        try
        {
            var errorLog = new ErrorLog
            {
                PlayerId = playerId,
                ErrorMessage = errorMessage,
                StackTrace = stackTrace,
                Context = context,
                Timestamp = DateTime.UtcNow
            };

            _context.ErrorLogs.Add(errorLog);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Критическая ошибка при логировании ошибки: {Error}", ex.Message);
        }
    }
}
