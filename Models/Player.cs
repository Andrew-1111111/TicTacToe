namespace TicTacToe.Models;

public class Player
{
    public long Id { get; set; }
    public long TelegramUserId { get; set; }
    public string? Username { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? LastPlayedAt { get; set; }
    
    public int GamesPlayed { get; set; }
    public int Wins { get; set; }
    public int Losses { get; set; }
    
    public List<GameSession> GameSessions { get; set; } = new();
    public List<GameAction> GameActions { get; set; } = new();
    public List<PromoCode> PromoCodes { get; set; } = new();
}
