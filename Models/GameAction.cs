namespace TicTacToe.Models;

public class GameAction
{
    public long Id { get; set; }
    public long GameSessionId { get; set; }
    public GameSession GameSession { get; set; } = null!;
    
    public long? PlayerId { get; set; }
    public Player? Player { get; set; }
    
    public string ActionType { get; set; } = string.Empty; // "Move", "GameStart", "GameEnd"
    public int? Position { get; set; } // 0-8 для хода
    public string? Symbol { get; set; } // "X" или "O"
    public string? Details { get; set; } // Дополнительная информация
    
    public DateTime Timestamp { get; set; }
}
