namespace TicTacToe.Models;

public class ErrorLog
{
    public long Id { get; set; }
    public long? PlayerId { get; set; }
    public string? ErrorMessage { get; set; }
    public string? StackTrace { get; set; }
    public string? Context { get; set; } // Дополнительный контекст ошибки
    public DateTime Timestamp { get; set; }
}