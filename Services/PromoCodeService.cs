namespace TicTacToe.Services;

public class PromoCodeService
{
    private readonly Random _random = new();

    public string GeneratePromoCode()
    {
        const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // Исключаем похожие символы
        return new string(Enumerable.Repeat(chars, 5)
            .Select(s => s[_random.Next(s.Length)]).ToArray());
    }
}
