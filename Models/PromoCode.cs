namespace TicTacToe.Models;

public class PromoCode
{
    public long Id { get; set; }
    public long PlayerId { get; set; }
    public Player Player { get; set; } = null!;
    
    public string Code { get; set; } = string.Empty;
    public bool IsUsed { get; set; } = false;
    public DateTime CreatedAt { get; set; }
    public DateTime? UsedAt { get; set; }
}
