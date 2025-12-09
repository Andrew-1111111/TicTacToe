namespace TicTacToe.Models;

public class GameSession
{
    public long Id { get; set; }
    public long PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    
    public string BoardState { get; set; } = "         "; // 9 символов для 3x3
    public bool IsPlayerTurn { get; set; } = true;
    public bool IsFinished { get; set; } = false;
    public string? Winner { get; set; } // "Player", "Computer", "Draw"
    
    public DateTime CreatedAt { get; set; }
    public DateTime? FinishedAt { get; set; }
    
    public List<GameAction> Actions { get; set; } = new();
}
