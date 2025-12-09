using System.Linq;
using Microsoft.EntityFrameworkCore;
using Telegram.Bot;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using TicTacToe.Data;
using TicTacToe.Models;

namespace TicTacToe.Services;

public class TelegramBotService : BackgroundService
{
    private readonly ITelegramBotClient _botClient;
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<TelegramBotService> _logger;
    private readonly PromoCodeService _promoCodeService;
    private readonly ImageGenerationService _imageGenerationService;
    private readonly UpdateHandler _updateHandler;

    public TelegramBotService(
        IConfiguration configuration,
        IServiceProvider serviceProvider,
        ILogger<TelegramBotService> logger,
        PromoCodeService promoCodeService,
        ImageGenerationService imageGenerationService)
    {
        var token = configuration["TelegramBot:Token"];
        if (string.IsNullOrEmpty(token))
        {
            throw new InvalidOperationException("Telegram bot token не настроен в appsettings.json");
        }

        _botClient = new TelegramBotClient(token);
        _serviceProvider = serviceProvider;
        _logger = logger;
        _promoCodeService = promoCodeService;
        _imageGenerationService = imageGenerationService;
        _updateHandler = new UpdateHandler(this);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var receiverOptions = new ReceiverOptions
        {
            AllowedUpdates = Array.Empty<UpdateType>()
        };

        _botClient.StartReceiving(
            updateHandler: _updateHandler,
            receiverOptions: receiverOptions,
            cancellationToken: stoppingToken
        );

        var me = await _botClient.GetMe(cancellationToken: stoppingToken);
        _logger.LogInformation("Бот @{BotUsername} запущен", me.Username);
    }

    private class UpdateHandler : IUpdateHandler
    {
        private readonly TelegramBotService _parent;

        public UpdateHandler(TelegramBotService parent)
        {
            _parent = parent;
        }

        public async Task HandleUpdateAsync(ITelegramBotClient botClient, Update update, CancellationToken cancellationToken)
        {
            try
            {
                if (update.CallbackQuery != null)
                {
                    await _parent.HandleCallbackQueryAsync(update.CallbackQuery, cancellationToken);
                }
                else if (update.Message != null)
                {
                    await _parent.HandleMessageAsync(update.Message, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _parent._logger.LogError(ex, "Ошибка при обработке обновления");
                await _parent.LogErrorToDatabaseAsync(update.Message?.From?.Id, ex);
            }
        }

        public Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, HandleErrorSource errorSource, CancellationToken cancellationToken)
        {
            var errorMessage = exception switch
            {
                ApiRequestException apiRequestException
                    => $"Telegram API Error:\n[{apiRequestException.ErrorCode}]\n{apiRequestException.Message}",
                _ => exception.ToString()
            };

            _parent._logger.LogError(exception, "Ошибка при обработке обновления (Source: {ErrorSource}): {ErrorMessage}", errorSource, errorMessage);
            return Task.CompletedTask;
        }
    }

    private async Task HandleMessageAsync(Message message, CancellationToken cancellationToken)
    {
        if (message.Text == null) return;

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var userId = message.From!.Id;
        var username = message.From.Username;
        var firstName = message.From.FirstName;
        var lastName = message.From.LastName;

        // Регистрируем или обновляем игрока
        var player = await GetOrCreatePlayerAsync(context, userId, username, firstName, lastName);

        switch (message.Text)
        {
            case "/start":
                await SendWelcomeMessageAsync(message.Chat.Id, cancellationToken);
                break;
            case "/newgame":
            case "🎮 Новая игра":
                await StartNewGameAsync(context, player, message.Chat.Id, cancellationToken);
                break;
            case "/stats":
            case "📊 Моя статистика":
                await SendStatsAsync(context, player, message.Chat.Id, cancellationToken);
                break;
            default:
                await _botClient.SendMessage(
                    chatId: message.Chat.Id,
                    text: "👋 Привет! Используй /start для начала или /newgame для новой игры!",
                    cancellationToken: cancellationToken);
                break;
        }
    }

    private async Task HandleCallbackQueryAsync(CallbackQuery callbackQuery, CancellationToken cancellationToken)
    {
        if (callbackQuery.Data == null || callbackQuery.Message == null) return;

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var userId = callbackQuery.From.Id;
        var player = await GetOrCreatePlayerAsync(context, userId, callbackQuery.From.Username, 
            callbackQuery.From.FirstName, callbackQuery.From.LastName);

        // Парсим callback data: "move_{sessionId}_{position}", "newgame_{sessionId}", "copy_promo_{promoCode}"
        var parts = callbackQuery.Data.Split('_');
        if (parts.Length == 3 && parts[0] == "move")
        {
            if (long.TryParse(parts[1], out var sessionId) && int.TryParse(parts[2], out var position))
            {
                await ProcessMoveAsync(context, player, sessionId, position, callbackQuery.Message.Chat.Id, cancellationToken);
                await _botClient.AnswerCallbackQuery(callbackQueryId: callbackQuery.Id, cancellationToken: cancellationToken);
            }
        }
        else if (parts.Length == 2 && parts[0] == "newgame")
        {
            await StartNewGameAsync(context, player, callbackQuery.Message.Chat.Id, cancellationToken);
            await _botClient.AnswerCallbackQuery(callbackQueryId: callbackQuery.Id, cancellationToken: cancellationToken);
        }
        else if (parts.Length >= 3 && parts[0] == "copy" && parts[1] == "promo")
        {
            // Извлекаем промокод из callback data
            var promoCode = string.Join("_", parts.Skip(2));
            
            // Отправляем промокод отдельным сообщением в формате кода для легкого копирования
            await _botClient.SendMessage(
                chatId: callbackQuery.Message.Chat.Id,
                text: $"📋 *Промокод для копирования:* `{promoCode}`\n\n💡 *Нажми на промокод выше, чтобы скопировать его*",
                parseMode: ParseMode.Markdown,
                cancellationToken: cancellationToken);
            
            // Показываем уведомление о том, что промокод отправлен
            await _botClient.AnswerCallbackQuery(
                callbackQueryId: callbackQuery.Id,
                text: "✅ Промокод отправлен! Нажми на него, чтобы скопировать",
                cancellationToken: cancellationToken);
        }
    }

    private async Task SendWelcomeMessageAsync(long chatId, CancellationToken cancellationToken)
    {
        // Генерируем и отправляем изображение
        await using var imageStream = await _imageGenerationService.GenerateWelcomeImageAsync();
        var inputFile = InputFile.FromStream(imageStream, "welcome.png");
        
        var message = "🌟 *Привет!* 🌟\n\n" +
                     "🎯 Готов к увлекательной игре?\n" +
                     "🤖 Твой умный соперник уже ждёт!\n\n" +
                     "💎 *Что тебя ждёт:*\n" +
                     "  ✨ Захватывающие партии\n" +
                     "  🏆 Промокоды за каждую победу\n" +
                     "  📊 Детальная статистика\n" +
                     "  🎨 Красивый интерфейс\n\n" +
                     "💪 *Готов показать свои способности?*";

        var keyboard = new ReplyKeyboardMarkup(new[]
        {
            new KeyboardButton[] { "🎮 Новая игра" },
            new KeyboardButton[] { "📊 Моя статистика" }
        })
        {
            ResizeKeyboard = true
        };

        await _botClient.SendPhoto(
            chatId: chatId,
            photo: inputFile,
            caption: message,
            parseMode: ParseMode.Markdown,
            replyMarkup: keyboard,
            cancellationToken: cancellationToken);
    }

    private async Task StartNewGameAsync(ApplicationDbContext context, Player player, long chatId, CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var gameService = scope.ServiceProvider.GetRequiredService<GameService>();
        var session = await gameService.CreateGameSessionAsync(player.Id);
        await SendGameBoardAsync(context, session, chatId, cancellationToken);
    }

    private async Task ProcessMoveAsync(ApplicationDbContext context, Player player, long sessionId, int position, 
        long chatId, CancellationToken cancellationToken)
    {
        var session = await context.GameSessions
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.PlayerId == player.Id);

        if (session == null || session.IsFinished)
        {
            await using var imageStream = await _imageGenerationService.GenerateErrorImageAsync("warning");
            var inputFile = InputFile.FromStream(imageStream, "error.png");
            
            await _botClient.SendPhoto(
                chatId: chatId,
                photo: inputFile,
                caption: "⚠️ Игра завершена или не найдена.\n\n🎮 Давай начнём новую партию!",
                cancellationToken: cancellationToken);
            return;
        }

        using var scope = _serviceProvider.CreateScope();
        var gameService = scope.ServiceProvider.GetRequiredService<GameService>();
        var success = await gameService.ProcessPlayerMoveAsync(sessionId, player.Id, position);
        if (!success)
        {
            await using var imageStream = await _imageGenerationService.GenerateErrorImageAsync("error");
            var inputFile = InputFile.FromStream(imageStream, "error.png");
            
            await _botClient.SendPhoto(
                chatId: chatId,
                photo: inputFile,
                caption: "❌ Эта клетка уже занята!\n\n💡 Выбери свободную клетку для хода.",
                cancellationToken: cancellationToken);
            return;
        }

        // Обновляем сессию из БД
        await context.Entry(session).ReloadAsync();
        session = await context.GameSessions.FindAsync(sessionId);

        if (session == null) return;

        // Отправляем обновленную доску
        await SendGameBoardAsync(context, session, chatId, cancellationToken);

        // Обрабатываем результат игры
        if (session.IsFinished)
        {
            if (session.Winner == "Player")
            {
                // Генерируем промокод
                var promoCode = _promoCodeService.GeneratePromoCode();
                var promoCodeEntity = new PromoCode
                {
                    PlayerId = player.Id,
                    Code = promoCode,
                    CreatedAt = DateTime.UtcNow
                };

                context.PromoCodes.Add(promoCodeEntity);
                await context.SaveChangesAsync();

                // Генерируем и отправляем изображение победы
                await using var winImageStream = await _imageGenerationService.GenerateWinImageAsync(promoCode);
                var winInputFile = InputFile.FromStream(winImageStream, "win.png");
                
                var winMessage = $"🎉 *Поздравляю с победой!* 🎉\n\n" +
                               $"💎 *Твой промокод на скидку:* `{promoCode}`\n\n" +
                               $"✨ Используй его при следующей покупке!\n\n" +
                               $"🌟 *Настоящий мастер игры!*";

                // Создаем кнопку для копирования промокода
                var copyKeyboard = new InlineKeyboardMarkup(new[]
                {
                    InlineKeyboardButton.WithCallbackData($"📋 Скопировать промокод: {promoCode}", $"copy_promo_{promoCode}")
                });

                await _botClient.SendPhoto(
                    chatId: chatId,
                    photo: winInputFile,
                    caption: winMessage,
                    parseMode: ParseMode.Markdown,
                    replyMarkup: copyKeyboard,
                    cancellationToken: cancellationToken);
            }
            else if (session.Winner == "Computer")
            {
                // Генерируем и отправляем изображение поражения
                await using var loseImageStream = await _imageGenerationService.GenerateLoseImageAsync();
                var loseInputFile = InputFile.FromStream(loseImageStream, "lose.png");
                
                var loseMessage = "😔 На этот раз победа досталась компьютеру...\n\n" +
                                "💪 Но не расстраивайся!\n" +
                                "✨ Каждая игра добавляет опыта!\n" +
                                "🎯 Продолжай тренироваться!\n\n" +
                                "🎮 *Готов попробовать ещё раз?*";

                // Предложение сыграть снова
                var inlineKeyboard = new InlineKeyboardMarkup(new[]
                {
                    InlineKeyboardButton.WithCallbackData("🎮 Играть снова", "newgame_0")
                });

                await _botClient.SendPhoto(
                    chatId: chatId,
                    photo: loseInputFile,
                    caption: loseMessage,
                    replyMarkup: inlineKeyboard,
                    cancellationToken: cancellationToken);

                // Отправляем сообщение в требуемом формате
                await _botClient.SendMessage(
                    chatId: chatId,
                    text: "Проигрыш...",
                    cancellationToken: cancellationToken);
            }
            else // Draw
            {
                // Генерируем и отправляем изображение ничьей
                await using var drawImageStream = await _imageGenerationService.GenerateDrawImageAsync();
                var drawInputFile = InputFile.FromStream(drawImageStream, "draw.png");
                
                var drawMessage = "🤝 *Ничья! Равная игра!*\n\n" +
                               "✨ Отличная стратегия!\n" +
                               "💪 Оба игрока были на высоте!\n\n" +
                               "🎮 *Хочешь сыграть ещё раз?*";

                var inlineKeyboard = new InlineKeyboardMarkup(new[]
                {
                    InlineKeyboardButton.WithCallbackData("🎮 Играть снова", "newgame_0")
                });

                await _botClient.SendPhoto(
                    chatId: chatId,
                    photo: drawInputFile,
                    caption: drawMessage,
                    parseMode: ParseMode.Markdown,
                    replyMarkup: inlineKeyboard,
                    cancellationToken: cancellationToken);
            }
        }
    }

    private async Task SendGameBoardAsync(ApplicationDbContext context, GameSession session, long chatId, CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var gameService = scope.ServiceProvider.GetRequiredService<GameService>();
        var board = gameService.GetBoardFromState(session.BoardState);

        // Генерируем изображение игрового поля
        await using var boardImageStream = await _imageGenerationService.GenerateBoardImageAsync(board);
        var boardInputFile = InputFile.FromStream(boardImageStream, "board.png");

        string caption;
        if (session.IsFinished)
        {
            if (session.Winner == "Player")
            {
                caption = $"🏆 *Игра завершена! Победа за тобой!* 🏆";
            }
            else if (session.Winner == "Computer")
            {
                caption = $"💔 *Игра завершена. Компьютер выиграл.*";
            }
            else
            {
                caption = $"🤝 *Ничья! Отличная игра!*";
            }
        }
        else if (session.IsPlayerTurn)
        {
            var progressBar = GetProgressBar(GetGameProgress(board));
            caption = $"🎯 *Твоя очередь!* 🎯\n{progressBar}";
        }
        else
        {
            caption = $"🤔 *Компьютер думает...*";
        }

        var inlineKeyboard = BuildGameKeyboard(session.Id, board, !session.IsFinished && session.IsPlayerTurn);

        await _botClient.SendPhoto(
            chatId: chatId,
            photo: boardInputFile,
            caption: caption,
            parseMode: ParseMode.Markdown,
            replyMarkup: inlineKeyboard,
            cancellationToken: cancellationToken);
    }

    private static int GetGameProgress(char[] board)
    {
        var filled = board.Count(cell => cell != ' ');
        return (filled * 100) / 9;
    }

    private static string GetProgressBar(int percentage)
    {
        var filled = percentage / 10;
        var empty = 10 - filled;
        return $"📊 Прогресс: [{new string('█', filled)}{new string('░', empty)}] {percentage}%";
    }

    private InlineKeyboardMarkup BuildGameKeyboard(long sessionId, char[] board, bool isPlayerTurn)
    {
        var buttons = new List<InlineKeyboardButton[]>();

        for (int i = 0; i < 9; i += 3)
        {
            var row = new List<InlineKeyboardButton>();
            for (int j = 0; j < 3; j++)
            {
                var pos = i + j;
                var cell = board[pos];

                if (cell == ' ' && isPlayerTurn)
                {
                    // Кнопка с эмодзи для свободной клетки
                    var emoji = GetPositionEmoji(pos);
                    row.Add(InlineKeyboardButton.WithCallbackData(emoji, $"move_{sessionId}_{pos}"));
                }
                else if (cell == 'X')
                {
                    // X для хода игрока
                    row.Add(InlineKeyboardButton.WithCallbackData("❌", "used"));
                }
                else if (cell == 'O')
                {
                    // O для хода компьютера (нолик с дыркой в центре)
                    // В Telegram нельзя использовать кастомные изображения в кнопках, используем стандартный нолик
                    row.Add(InlineKeyboardButton.WithCallbackData("⭕", "used"));
                }
                else
                {
                    // Неактивная кнопка
                    row.Add(InlineKeyboardButton.WithCallbackData("⚪", "used"));
                }
            }
            buttons.Add(row.ToArray());
        }

        if (!isPlayerTurn)
        {
            buttons.Add(new[] { InlineKeyboardButton.WithCallbackData("🤔 Компьютер думает...", "wait") });
        }

        return new InlineKeyboardMarkup(buttons);
    }

    private async Task SendStatsAsync(ApplicationDbContext context, Player player, long chatId, CancellationToken cancellationToken)
    {
        var winRate = player.GamesPlayed > 0 
            ? Math.Round((double)player.Wins / player.GamesPlayed * 100, 1) 
            : 0;

        // Генерируем и отправляем изображение статистики
        await using var statsImageStream = await _imageGenerationService.GenerateStatsImageAsync(
            player.GamesPlayed, 
            player.Wins, 
            player.Losses, 
            player.PromoCodes.Count, 
            winRate);
        var statsInputFile = InputFile.FromStream(statsImageStream, "stats.png");
        
        var winRateBar = GetWinRateBar((int)winRate);
        
        var stats = $"📈 *Твоя статистика игр*\n\n" +
                   $"  🎮 Игр сыграно: *{player.GamesPlayed}*\n" +
                   $"  🏆 Побед: *{player.Wins}*\n" +
                   $"  💔 Поражений: *{player.Losses}*\n" +
                   $"  💎 Промокодов: *{player.PromoCodes.Count}*\n\n" +
                   $"📊 Процент побед: *{winRate}%*\n" +
                   $"{winRateBar}\n\n";

        // Добавляем мотивационное сообщение
        if (winRate >= 70)
        {
            stats += "🌟 *Настоящий мастер!*\n";
            stats += "Продолжай в том же духе! 💪";
        }
        else if (winRate >= 50)
        {
            stats += "✨ *Отличные результаты!*\n";
            stats += "Ты на правильном пути! 🎯";
        }
        else if (player.GamesPlayed > 0)
        {
            stats += "💪 *Не сдавайся!*\n";
            stats += "Каждая игра делает опытнее! 📚";
        }
        else
        {
            stats += "🎮 *Начни свою первую игру!*\n";
            stats += "Покажи свои способности! 🚀";
        }

        await _botClient.SendPhoto(
            chatId: chatId,
            photo: statsInputFile,
            caption: stats,
            parseMode: ParseMode.Markdown,
            cancellationToken: cancellationToken);
    }

    private static string GetPositionEmoji(int position) => "⚪";

    private static string GetWinRateBar(int winRate)
    {
        var filled = winRate / 10;
        var empty = 10 - filled;
        var bar = $"[{new string('█', filled)}{new string('░', empty)}]";
        
        return winRate switch
        {
            >= 70 => $"  {bar} 🌟",
            >= 50 => $"  {bar} ✨",
            > 0 => $"  {bar} 💪",
            _ => $"  {bar} 🎯"
        };
    }

    private async Task<Player> GetOrCreatePlayerAsync(ApplicationDbContext context, long telegramUserId, 
        string? username, string? firstName, string? lastName)
    {
        var player = await context.Players
            .FirstOrDefaultAsync(p => p.TelegramUserId == telegramUserId);

        if (player == null)
        {
            player = new Player
            {
                TelegramUserId = telegramUserId,
                Username = username,
                FirstName = firstName,
                LastName = lastName,
                CreatedAt = DateTime.UtcNow
            };

            context.Players.Add(player);
            await context.SaveChangesAsync();
            _logger.LogInformation("Создан новый игрок: {UserId}", telegramUserId);
        }
        else
        {
            // Обновляем информацию, если изменилась
            if (player.Username != username || player.FirstName != firstName || player.LastName != lastName)
            {
                player.Username = username;
                player.FirstName = firstName;
                player.LastName = lastName;
                await context.SaveChangesAsync();
            }
        }

        return player;
    }

    private async Task LogErrorToDatabaseAsync(long? userId, Exception ex)
    {
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var gameService = scope.ServiceProvider.GetRequiredService<GameService>();
            await gameService.LogErrorAsync(userId, ex.Message, ex.StackTrace, ex.GetType().Name);
        }
        catch
        {
            // Игнорируем ошибки логирования ошибок
        }
    }

    private Task HandlePollingErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Ошибка при опросе Telegram API");
        return Task.CompletedTask;
    }
}
