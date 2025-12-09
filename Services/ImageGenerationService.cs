using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Drawing.Processing;
using SixLabors.ImageSharp.Drawing;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using SixLabors.Fonts;

namespace TicTacToe.Services;

public class ImageGenerationService
{
    private readonly FontCollection _fontCollection;
    private Font? _defaultFont;
    private Font? _titleFont;
    private Font? _largeFont;

    public ImageGenerationService()
    {
        _fontCollection = new FontCollection();
        LoadFonts();
    }

    private void LoadFonts()
    {
        try
        {
            // Пытаемся загрузить системные шрифты
            var systemFonts = SystemFonts.Collection;
            if (systemFonts.TryGet("Arial", out var arial))
            {
                _defaultFont = arial.CreateFont(24);
                _titleFont = arial.CreateFont(36, FontStyle.Bold);
                _largeFont = arial.CreateFont(48, FontStyle.Bold);
            }
            else if (systemFonts.TryGet("Segoe UI", out var segoe))
            {
                _defaultFont = segoe.CreateFont(24);
                _titleFont = segoe.CreateFont(36, FontStyle.Bold);
                _largeFont = segoe.CreateFont(48, FontStyle.Bold);
            }
            else
            {
                // Используем встроенный шрифт как fallback
                var fontFamily = _fontCollection.AddSystemFonts().Families.FirstOrDefault();
                if (fontFamily.Name != null)
                {
                    _defaultFont = fontFamily.CreateFont(24);
                    _titleFont = fontFamily.CreateFont(36, FontStyle.Bold);
                    _largeFont = fontFamily.CreateFont(48, FontStyle.Bold);
                }
            }
        }
        catch
        {
            // Если не удалось загрузить шрифты, используем значения по умолчанию
        }

        // Fallback на минимальные шрифты
        _defaultFont ??= SystemFonts.CreateFont("Arial", 24);
        _titleFont ??= SystemFonts.CreateFont("Arial", 36, FontStyle.Bold);
        _largeFont ??= SystemFonts.CreateFont("Arial", 48, FontStyle.Bold);
    }

    private void DrawConfetti(IImageProcessingContext ctx, int width, int height, Random random)
    {
        // Цвета для конфетти
        var confettiColors = new[]
        {
            Color.FromRgb(255, 0, 0),      // Красный
            Color.FromRgb(0, 255, 0),      // Зеленый
            Color.FromRgb(0, 0, 255),      // Синий
            Color.FromRgb(255, 255, 0),    // Желтый
            Color.FromRgb(255, 0, 255),    // Пурпурный
            Color.FromRgb(0, 255, 255),    // Голубой
            Color.FromRgb(255, 165, 0),    // Оранжевый
            Color.FromRgb(255, 192, 203),   // Розовый
            Color.FromRgb(128, 0, 128),    // Фиолетовый
            Color.FromRgb(255, 215, 0)     // Золотой
        };

        // Рисуем множество конфетти (кружков разного размера)
        for (int i = 0; i < 80; i++)
        {
            var x = random.Next(0, width);
            var y = random.Next(0, height);
            var size = random.Next(3, 12);
            var color = confettiColors[random.Next(confettiColors.Length)];
            
            // Рисуем круг конфетти
            ctx.Fill(new SolidBrush(color), new EllipsePolygon(x, y, size, size));
        }

        // Рисуем несколько больших конфетти для эффекта
        for (int i = 0; i < 15; i++)
        {
            var x = random.Next(0, width);
            var y = random.Next(0, height);
            var size = random.Next(8, 18);
            var color = confettiColors[random.Next(confettiColors.Length)];
            var alphaColor = color.WithAlpha(0.7f);
            
            ctx.Fill(new SolidBrush(alphaColor), new EllipsePolygon(x, y, size, size));
        }
    }

    private void DrawDecorativeFrame(IImageProcessingContext ctx, int width, int height, Color frameColor, int borderWidth, int cornerRadius = 20)
    {
        var x = borderWidth / 2;
        var y = borderWidth / 2;
        var w = width - borderWidth;
        var h = height - borderWidth;

        // Рисуем внешнюю рамку с закругленными углами
        var pen = new SolidPen(frameColor, borderWidth);
        
        // Верхняя линия
        ctx.DrawLine(pen, new PointF(x + cornerRadius, y), new PointF(x + w - cornerRadius, y));
        
        // Правая линия
        ctx.DrawLine(pen, new PointF(x + w, y + cornerRadius), new PointF(x + w, y + h - cornerRadius));
        
        // Нижняя линия
        ctx.DrawLine(pen, new PointF(x + w - cornerRadius, y + h), new PointF(x + cornerRadius, y + h));
        
        // Левая линия
        ctx.DrawLine(pen, new PointF(x, y + h - cornerRadius), new PointF(x, y + cornerRadius));

        // Рисуем закругленные углы (через маленькие круги)
        var cornerSize = cornerRadius * 2;
        var cornerPen = new SolidPen(frameColor, borderWidth);
        
        // Верхний левый угол - дуга через круг
        ctx.Draw(cornerPen, new EllipsePolygon(x + cornerRadius, y + cornerRadius, cornerSize, cornerSize));
        
        // Верхний правый угол - дуга через круг
        ctx.Draw(cornerPen, new EllipsePolygon(x + w - cornerRadius, y + cornerRadius, cornerSize, cornerSize));
        
        // Нижний правый угол - дуга через круг
        ctx.Draw(cornerPen, new EllipsePolygon(x + w - cornerRadius, y + h - cornerRadius, cornerSize, cornerSize));
        
        // Нижний левый угол - дуга через круг
        ctx.Draw(cornerPen, new EllipsePolygon(x + cornerRadius, y + h - cornerRadius, cornerSize, cornerSize));

        // Рисуем внутреннюю декоративную линию с закругленными углами
        var innerOffset = borderWidth + 8;
        var innerX = x + innerOffset;
        var innerY = y + innerOffset;
        var innerW = w - innerOffset * 2;
        var innerH = h - innerOffset * 2;
        var innerRadius = Math.Max(5, cornerRadius - 5);

        var innerColor = frameColor.WithAlpha(0.5f);
        var innerPen = new SolidPen(innerColor, 2);
        
        // Внутренние линии
        ctx.DrawLine(innerPen, new PointF(innerX + innerRadius, innerY), new PointF(innerX + innerW - innerRadius, innerY));
        ctx.DrawLine(innerPen, new PointF(innerX + innerW, innerY + innerRadius), new PointF(innerX + innerW, innerY + innerH - innerRadius));
        ctx.DrawLine(innerPen, new PointF(innerX + innerW - innerRadius, innerY + innerH), new PointF(innerX + innerRadius, innerY + innerH));
        ctx.DrawLine(innerPen, new PointF(innerX, innerY + innerH - innerRadius), new PointF(innerX, innerY + innerRadius));
        
        // Внутренние закругленные углы (через маленькие круги)
        var innerCornerSize = innerRadius * 2;
        var innerCornerPen = new SolidPen(innerColor, 2);
        ctx.Draw(innerCornerPen, new EllipsePolygon(innerX + innerRadius, innerY + innerRadius, innerCornerSize, innerCornerSize));
        ctx.Draw(innerCornerPen, new EllipsePolygon(innerX + innerW - innerRadius, innerY + innerRadius, innerCornerSize, innerCornerSize));
        ctx.Draw(innerCornerPen, new EllipsePolygon(innerX + innerW - innerRadius, innerY + innerH - innerRadius, innerCornerSize, innerCornerSize));
        ctx.Draw(innerCornerPen, new EllipsePolygon(innerX + innerRadius, innerY + innerH - innerRadius, innerCornerSize, innerCornerSize));
    }

    public async Task<Stream> GenerateWelcomeImageAsync()
    {
        const int width = 800;
        const int height = 400;
        
        using var image = new Image<Rgba32>(width, height);
        
        // Градиентный фон
        var gradient = new LinearGradientBrush(
            new PointF(0, 0),
            new PointF(width, height),
            GradientRepetitionMode.None,
            new ColorStop(0, Color.FromRgb(255, 245, 250)),
            new ColorStop(1, Color.FromRgb(240, 230, 245)));

        var titleFont = _titleFont ?? SystemFonts.CreateFont("Arial", 36, FontStyle.Bold);
        var defaultFont = _defaultFont ?? SystemFonts.CreateFont("Arial", 24);
        
        image.Mutate(ctx =>
        {
            ctx.Fill(gradient)
               .DrawText(
                   new RichTextOptions(titleFont)
                   {
                       Origin = new PointF(width / 2, height / 2 - 50),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "🎮 КРЕСТИКИ-НОЛИКИ 🎮",
                   Brushes.Solid(Color.FromRgb(139, 69, 19)))
               .DrawText(
                   new RichTextOptions(defaultFont)
                   {
                       Origin = new PointF(width / 2, height / 2 + 50),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "✨ Добро пожаловать! ✨",
                   Brushes.Solid(Color.FromRgb(75, 0, 130)));
            
            // Рисуем декоративную рамку бинарно
            DrawDecorativeFrame(ctx, width, height, Color.FromRgb(255, 182, 193), 50, 25);
        });

        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;
        return stream;
    }

    public async Task<Stream> GenerateWinImageAsync(string promoCode)
    {
        const int width = 800;
        const int height = 500;
        
        using var image = new Image<Rgba32>(width, height);
        
        // Розово-золотой градиент
        var gradient = new LinearGradientBrush(
            new PointF(0, 0),
            new PointF(width, height),
            GradientRepetitionMode.None,
            new ColorStop(0, Color.FromRgb(255, 215, 0)),
            new ColorStop(1, Color.FromRgb(255, 192, 203)));

        var largeFont = _largeFont ?? SystemFonts.CreateFont("Arial", 48, FontStyle.Bold);
        var defaultFont = _defaultFont ?? SystemFonts.CreateFont("Arial", 24);
        var titleFont = _titleFont ?? SystemFonts.CreateFont("Arial", 36, FontStyle.Bold);
        var random = new Random();
        
        image.Mutate(ctx =>
        {
            ctx.Fill(gradient);
            
            // Рисуем конфетти ПЕРЕД текстом, чтобы создать эффект праздника
            DrawConfetti(ctx, width, height, random);
            
            ctx.DrawText(
                   new RichTextOptions(largeFont)
                   {
                       Origin = new PointF(width / 2, height / 2 - 80),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "ПОБЕДА!",
                   Brushes.Solid(Color.FromRgb(139, 69, 19)))
               .DrawText(
                   new RichTextOptions(defaultFont)
                   {
                       Origin = new PointF(width / 2, height / 2 - 20),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "Победа за тобой!",
                   Brushes.Solid(Color.FromRgb(75, 0, 130)))
               .DrawText(
                   new RichTextOptions(titleFont)
                   {
                       Origin = new PointF(width / 2, height / 2 + 60),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   $"Промокод: {promoCode}",
                   Brushes.Solid(Color.FromRgb(139, 69, 19)));
            
            // Рисуем декоративную рамку бинарно
            DrawDecorativeFrame(ctx, width, height, Color.FromRgb(255, 215, 0), 60, 30);
        });

        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;
        return stream;
    }

    public async Task<Stream> GenerateLoseImageAsync()
    {
        const int width = 800;
        const int height = 400;
        
        using var image = new Image<Rgba32>(width, height);
        
        // Мягкий фиолетово-розовый градиент
        var gradient = new LinearGradientBrush(
            new PointF(0, 0),
            new PointF(width, height),
            GradientRepetitionMode.None,
            new ColorStop(0, Color.FromRgb(230, 230, 250)),
            new ColorStop(1, Color.FromRgb(255, 240, 245)));

        var titleFont = _titleFont ?? SystemFonts.CreateFont("Arial", 36, FontStyle.Bold);
        var defaultFont = _defaultFont ?? SystemFonts.CreateFont("Arial", 24);
        
        image.Mutate(ctx =>
        {
            ctx.Fill(gradient)
               .DrawText(
                   new RichTextOptions(titleFont)
                   {
                       Origin = new PointF(width / 2, height / 2 - 40),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "Поражение",
                   Brushes.Solid(Color.FromRgb(75, 0, 130)))
               .DrawText(
                   new RichTextOptions(defaultFont)
                   {
                       Origin = new PointF(width / 2, height / 2 + 40),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "Компьютер выиграл партию",
                   Brushes.Solid(Color.FromRgb(139, 69, 19)));
            
            // Рисуем декоративную рамку бинарно
            DrawDecorativeFrame(ctx, width, height, Color.FromRgb(186, 85, 211), 50, 25);
        });

        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;
        return stream;
    }

    public async Task<Stream> GenerateDrawImageAsync()
    {
        const int width = 800;
        const int height = 400;
        
        using var image = new Image<Rgba32>(width, height);
        
        // Нежный лавандовый градиент
        var gradient = new LinearGradientBrush(
            new PointF(0, 0),
            new PointF(width, height),
            GradientRepetitionMode.None,
            new ColorStop(0, Color.FromRgb(230, 230, 250)),
            new ColorStop(1, Color.FromRgb(221, 160, 221)));

        var titleFont = _titleFont ?? SystemFonts.CreateFont("Arial", 36, FontStyle.Bold);
        var defaultFont = _defaultFont ?? SystemFonts.CreateFont("Arial", 24);
        
        image.Mutate(ctx =>
        {
            ctx.Fill(gradient)
               .DrawText(
                   new RichTextOptions(titleFont)
                   {
                       Origin = new PointF(width / 2, height / 2 - 40),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "НИЧЬЯ!",
                   Brushes.Solid(Color.FromRgb(75, 0, 130)))
               .DrawText(
                   new RichTextOptions(defaultFont)
                   {
                       Origin = new PointF(width / 2, height / 2 + 40),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "Отличная игра! Равная сила!",
                   Brushes.Solid(Color.FromRgb(139, 69, 19)));
            
            // Рисуем декоративную рамку бинарно
            DrawDecorativeFrame(ctx, width, height, Color.FromRgb(186, 85, 211), 50, 25);
        });

        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;
        return stream;
    }

    public async Task<Stream> GenerateStatsImageAsync(int gamesPlayed, int wins, int losses, int promoCodes, double winRate)
    {
        const int width = 800;
        const int height = 600;
        
        using var image = new Image<Rgba32>(width, height);
        
        // Градиентный фон
        var gradient = new LinearGradientBrush(
            new PointF(0, 0),
            new PointF(width, height),
            GradientRepetitionMode.None,
            new ColorStop(0, Color.FromRgb(255, 245, 250)),
            new ColorStop(1, Color.FromRgb(240, 230, 245)));

        var statsText = $"📊 СТАТИСТИКА 📊\n\n" +
                       $"🎮 Игр сыграно: {gamesPlayed}\n" +
                       $"🏆 Побед: {wins}\n" +
                       $"💔 Поражений: {losses}\n" +
                       $"💎 Промокодов: {promoCodes}\n\n" +
                       $"📈 Процент побед: {winRate:F1}%";

        var titleFont = _titleFont ?? SystemFonts.CreateFont("Arial", 36, FontStyle.Bold);
        var defaultFont = _defaultFont ?? SystemFonts.CreateFont("Arial", 24);
        
        image.Mutate(ctx =>
        {
            ctx.Fill(gradient)
               .DrawText(
                   new RichTextOptions(titleFont)
                   {
                       Origin = new PointF(width / 2, height / 2 - 120),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   "📊 СТАТИСТИКА 📊",
                   Brushes.Solid(Color.FromRgb(139, 69, 19)))
               .DrawText(
                   new RichTextOptions(defaultFont)
                   {
                       Origin = new PointF(width / 2, height / 2 + 40),
                       HorizontalAlignment = HorizontalAlignment.Center,
                       VerticalAlignment = VerticalAlignment.Center
                   },
                   $"🎮 Игр: {gamesPlayed}  🏆 Побед: {wins}\n💔 Поражений: {losses}  💎 Промокодов: {promoCodes}\n\n📈 Процент побед: {winRate:F1}%",
                   Brushes.Solid(Color.FromRgb(75, 0, 130)));
            
            // Рисуем декоративную рамку бинарно
            DrawDecorativeFrame(ctx, width, height, Color.FromRgb(255, 182, 193), 50, 25);
        });

        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;
        return stream;
    }

    public async Task<Stream> GenerateErrorImageAsync(string errorType)
    {
        const int width = 600;
        const int height = 300;
        
        using var image = new Image<Rgba32>(width, height);
        
        var gradient = new LinearGradientBrush(
            new PointF(0, 0),
            new PointF(width, height),
            GradientRepetitionMode.None,
            new ColorStop(0, Color.FromRgb(255, 240, 245)),
            new ColorStop(1, Color.FromRgb(255, 228, 225)));

        var emoji = errorType == "warning" ? "⚠️" : "❌";
        var text = errorType == "warning" ? "ОШИБКА" : "ОШИБКА";

        var titleFont = _titleFont ?? SystemFonts.CreateFont("Arial", 36, FontStyle.Bold);
        
        image.Mutate(ctx =>
        {
            ctx.Fill(gradient)
               .DrawText(
                   new RichTextOptions(titleFont)
                   {
                       Origin = new PointF(width / 2, height / 2),
                       HorizontalAlignment = HorizontalAlignment.Center
                   },
                   $"{emoji} {text} {emoji}",
                   Brushes.Solid(Color.FromRgb(220, 20, 60)));
            
            // Рисуем декоративную рамку бинарно
            DrawDecorativeFrame(ctx, width, height, Color.FromRgb(220, 20, 60), 40, 20);
        });

        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;
        return stream;
    }

    public async Task<Stream> GenerateBoardImageAsync(char[] board)
    {
        const int width = 700;
        const int height = 700;
        const int padding = 50;
        const int cellSize = (width - padding * 2) / 3;
        const int lineWidth = 5;
        const int cornerRadius = 25;
        const int shadowOffset = 8;
        
        using var image = new Image<Rgba32>(width, height);
        
        // Красивый градиентный фон (от светло-лавандового к нежно-розовому)
        var gradient = new LinearGradientBrush(
            new PointF(0, 0),
            new PointF(width, height),
            GradientRepetitionMode.None,
            new ColorStop(0f, Color.FromRgb(240, 230, 255)),
            new ColorStop(0.5f, Color.FromRgb(255, 245, 250)),
            new ColorStop(1f, Color.FromRgb(250, 240, 255)));

        image.Mutate(ctx =>
        {
            ctx.Fill(gradient);
            
            // Рисуем декоративных кошечек и собачек на фоне
            DrawCatsAndDogs(ctx, width, height, padding);
            
            // Рисуем декоративную рамку с тенью
            DrawRoundedBoardFrameWithShadow(ctx, width, height, Color.FromRgb(186, 85, 211), 8, cornerRadius, shadowOffset);
            
            // Рисуем клетки с тенями
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    var cellX = padding + col * cellSize;
                    var cellY = padding + row * cellSize;
                    
                    // Рисуем тень для клетки (простой прямоугольник)
                    var shadowRect = new RectangleF(cellX + shadowOffset / 2f, cellY + shadowOffset / 2f, cellSize, cellSize);
                    ctx.Fill(new SolidBrush(Color.FromRgba(0, 0, 0, 30)), shadowRect);
                    
                    // Рисуем саму клетку с градиентом
                    var cellRect = new RectangleF(cellX, cellY, cellSize, cellSize);
                    var cellGradient = new LinearGradientBrush(
                        new PointF(cellX, cellY),
                        new PointF(cellX + cellSize, cellY + cellSize),
                        GradientRepetitionMode.None,
                        new ColorStop(0f, Color.FromRgb(255, 255, 255)),
                        new ColorStop(1f, Color.FromRgb(250, 245, 255)));
                    ctx.Fill(cellGradient, cellRect);
                    
                    // Рисуем тонкую рамку для клетки
                    ctx.Draw(new SolidPen(Color.FromRgb(230, 220, 240), 2), cellRect);
                }
            }
            
            // Рисуем линии сетки с градиентом и тенью
            var gridColor = Color.FromRgb(186, 85, 211);
            var gridShadowColor = Color.FromRgba(186, 85, 211, 100);
            
            // Вертикальные линии с тенью
            var shadowPen = new SolidPen(gridShadowColor, lineWidth + 2);
            var gridPen = new SolidPen(gridColor, lineWidth);
            
            // Тень для вертикальных линий
            ctx.DrawLine(shadowPen, 
                new PointF(padding + cellSize + shadowOffset / 2, padding + shadowOffset / 2), 
                new PointF(padding + cellSize + shadowOffset / 2, height - padding + shadowOffset / 2));
            ctx.DrawLine(shadowPen, 
                new PointF(padding + cellSize * 2 + shadowOffset / 2, padding + shadowOffset / 2), 
                new PointF(padding + cellSize * 2 + shadowOffset / 2, height - padding + shadowOffset / 2));
            
            // Основные вертикальные линии
            ctx.DrawLine(gridPen, 
                new PointF(padding + cellSize, padding), 
                new PointF(padding + cellSize, height - padding));
            ctx.DrawLine(gridPen, 
                new PointF(padding + cellSize * 2, padding), 
                new PointF(padding + cellSize * 2, height - padding));
            
            // Тень для горизонтальных линий
            ctx.DrawLine(shadowPen, 
                new PointF(padding + shadowOffset / 2, padding + cellSize + shadowOffset / 2), 
                new PointF(width - padding + shadowOffset / 2, padding + cellSize + shadowOffset / 2));
            ctx.DrawLine(shadowPen, 
                new PointF(padding + shadowOffset / 2, padding + cellSize * 2 + shadowOffset / 2), 
                new PointF(width - padding + shadowOffset / 2, padding + cellSize * 2 + shadowOffset / 2));
            
            // Основные горизонтальные линии
            ctx.DrawLine(gridPen, 
                new PointF(padding, padding + cellSize), 
                new PointF(width - padding, padding + cellSize));
            ctx.DrawLine(gridPen, 
                new PointF(padding, padding + cellSize * 2), 
                new PointF(width - padding, padding + cellSize * 2));
            
            // Рисуем символы в клетках с улучшенным дизайном
            for (int row = 0; row < 3; row++)
            {
                for (int col = 0; col < 3; col++)
                {
                    var index = row * 3 + col;
                    var cellX = padding + col * cellSize + cellSize / 2;
                    var cellY = padding + row * cellSize + cellSize / 2;
                    
                    var cell = board[index];
                    if (cell == 'X')
                    {
                        // Рисуем красивый крестик с градиентом и тенью
                        var xSize = cellSize * 0.45f;
                        var xThickness = 12f;
                        
                        // Тень для крестика
                        var shadowOffsetX = 3f;
                        var shadowColor = Color.FromRgba(255, 20, 147, 150); // Розовая тень
                        ctx.DrawLine(new SolidPen(shadowColor, xThickness + 2), 
                            new PointF(cellX - xSize / 2 + shadowOffsetX, cellY - xSize / 2 + shadowOffsetX),
                            new PointF(cellX + xSize / 2 + shadowOffsetX, cellY + xSize / 2 + shadowOffsetX));
                        ctx.DrawLine(new SolidPen(shadowColor, xThickness + 2), 
                            new PointF(cellX + xSize / 2 + shadowOffsetX, cellY - xSize / 2 + shadowOffsetX),
                            new PointF(cellX - xSize / 2 + shadowOffsetX, cellY + xSize / 2 + shadowOffsetX));
                        
                        // Основной крестик (ярко-розовый)
                        ctx.DrawLine(new SolidPen(Color.FromRgb(255, 105, 180), xThickness), 
                            new PointF(cellX - xSize / 2, cellY - xSize / 2),
                            new PointF(cellX + xSize / 2, cellY + xSize / 2));
                        ctx.DrawLine(new SolidPen(Color.FromRgb(255, 105, 180), xThickness), 
                            new PointF(cellX + xSize / 2, cellY - xSize / 2),
                            new PointF(cellX - xSize / 2, cellY + xSize / 2));
                    }
                    else if (cell == 'O')
                    {
                        // Рисуем красивый нолик с градиентом и тенью
                        var oSize = cellSize * 0.4f;
                        var oThickness = 14f;
                        var innerSize = cellSize * 0.25f;
                        
                        // Тень для нолика
                        var shadowOffsetO = 3f;
                        var shadowColorO = Color.FromRgba(255, 20, 147, 150); // Розовая тень
                        ctx.Draw(new SolidPen(shadowColorO, oThickness + 2), 
                            new EllipsePolygon(cellX + shadowOffsetO, cellY + shadowOffsetO, oSize, oSize));
                        
                        // Рисуем внешний розовый круг
                        ctx.Draw(new SolidPen(Color.FromRgb(255, 105, 180), oThickness), 
                            new EllipsePolygon(cellX, cellY, oSize, oSize));
                        
                        // Рисуем белый центр с легкой тенью
                        ctx.Fill(new SolidBrush(Color.FromRgb(255, 255, 255)), 
                            new EllipsePolygon(cellX, cellY, innerSize, innerSize));
                        ctx.Draw(new SolidPen(Color.FromRgb(240, 240, 240), 2), 
                            new EllipsePolygon(cellX, cellY, innerSize, innerSize));
                    }
                    else
                    {
                        // Рисуем пустую клетку с легким эффектом
                        var emptySize = cellSize * 0.15f;
                        var emptyColor = Color.FromRgba(220, 220, 220, 100);
                        ctx.Fill(new SolidBrush(emptyColor), 
                            new EllipsePolygon(cellX, cellY, emptySize, emptySize));
                    }
                }
            }
        });

        var stream = new MemoryStream();
        await image.SaveAsPngAsync(stream);
        stream.Position = 0;
        return stream;
    }

    private void DrawCatsAndDogs(IImageProcessingContext ctx, int width, int height, int padding)
    {
        // Розовый цвет для кошечек и собачек
        var catColor = Color.FromRgba(255, 182, 193, 80); // LightPink с прозрачностью
        var dogColor = Color.FromRgba(255, 192, 203, 80); // Pink с прозрачностью
        
        // Кошечка в левом верхнем углу
        DrawCat(ctx, padding + 30, padding + 30, 25, catColor);
        
        // Собачка в правом верхнем углу
        DrawDog(ctx, width - padding - 30, padding + 30, 25, dogColor);
        
        // Кошечка в левом нижнем углу
        DrawCat(ctx, padding + 30, height - padding - 30, 25, catColor);
        
        // Собачка в правом нижнем углу
        DrawDog(ctx, width - padding - 30, height - padding - 30, 25, dogColor);
        
        // Маленькие кошечки и собачки по углам игрового поля
        var gameAreaX = padding + (width - padding * 2) / 3;
        var gameAreaY = padding + (height - padding * 2) / 3;
        
        // Маленькая кошечка слева от поля
        DrawCat(ctx, padding - 20, gameAreaY, 15, catColor);
        
        // Маленькая собачка справа от поля
        DrawDog(ctx, width - padding + 20, gameAreaY, 15, dogColor);
        
        // Маленькая кошечка сверху от поля
        DrawCat(ctx, gameAreaX, padding - 20, 15, catColor);
        
        // Маленькая собачка снизу от поля
        DrawDog(ctx, gameAreaX, height - padding + 20, 15, dogColor);
    }
    
    private void DrawCat(IImageProcessingContext ctx, float x, float y, float size, Color color)
    {
        // Голова кошечки (круг)
        ctx.Fill(new SolidBrush(color), new EllipsePolygon(x, y, size, size));
        
        // Ушки кошечки (треугольники через маленькие круги)
        var earSize = size * 0.3f;
        ctx.Fill(new SolidBrush(color), new EllipsePolygon(x - size * 0.3f, y - size * 0.3f, earSize, earSize));
        ctx.Fill(new SolidBrush(color), new EllipsePolygon(x + size * 0.3f, y - size * 0.3f, earSize, earSize));
        
        // Глазки (маленькие круги)
        var eyeSize = size * 0.15f;
        var eyeColor = Color.FromRgb(75, 0, 130);
        ctx.Fill(new SolidBrush(eyeColor), new EllipsePolygon(x - size * 0.2f, y - size * 0.1f, eyeSize, eyeSize));
        ctx.Fill(new SolidBrush(eyeColor), new EllipsePolygon(x + size * 0.2f, y - size * 0.1f, eyeSize, eyeSize));
        
        // Носик (маленький треугольник через круг)
        var noseSize = size * 0.1f;
        ctx.Fill(new SolidBrush(color), new EllipsePolygon(x, y + size * 0.1f, noseSize, noseSize * 0.7f));
    }
    
    private void DrawDog(IImageProcessingContext ctx, float x, float y, float size, Color color)
    {
        // Голова собачки (овал)
        ctx.Fill(new SolidBrush(color), new EllipsePolygon(x, y, size, size * 0.9f));
        
        // Ушки собачки (висячие, овалы)
        var earSize = size * 0.4f;
        ctx.Fill(new SolidBrush(color), new EllipsePolygon(x - size * 0.35f, y + size * 0.1f, earSize * 0.6f, earSize));
        ctx.Fill(new SolidBrush(color), new EllipsePolygon(x + size * 0.35f, y + size * 0.1f, earSize * 0.6f, earSize));
        
        // Глазки
        var eyeSize = size * 0.15f;
        var eyeColor = Color.FromRgb(75, 0, 130);
        ctx.Fill(new SolidBrush(eyeColor), new EllipsePolygon(x - size * 0.2f, y - size * 0.1f, eyeSize, eyeSize));
        ctx.Fill(new SolidBrush(eyeColor), new EllipsePolygon(x + size * 0.2f, y - size * 0.1f, eyeSize, eyeSize));
        
        // Носик
        var noseSize = size * 0.12f;
        ctx.Fill(new SolidBrush(color), new EllipsePolygon(x, y + size * 0.15f, noseSize, noseSize * 0.8f));
    }

    private void DrawRoundedBoardFrame(IImageProcessingContext ctx, int width, int height, Color frameColor, int borderWidth, int cornerRadius)
    {
        var x = borderWidth / 2;
        var y = borderWidth / 2;
        var w = width - borderWidth;
        var h = height - borderWidth;

        var pen = new SolidPen(frameColor, borderWidth);
        
        // Рисуем рамку с закругленными углами
        // Верхняя линия
        ctx.DrawLine(pen, new PointF(x + cornerRadius, y), new PointF(x + w - cornerRadius, y));
        
        // Правая линия
        ctx.DrawLine(pen, new PointF(x + w, y + cornerRadius), new PointF(x + w, y + h - cornerRadius));
        
        // Нижняя линия
        ctx.DrawLine(pen, new PointF(x + w - cornerRadius, y + h), new PointF(x + cornerRadius, y + h));
        
        // Левая линия
        ctx.DrawLine(pen, new PointF(x, y + h - cornerRadius), new PointF(x, y + cornerRadius));

        // Рисуем закругленные углы
        var cornerSize = cornerRadius * 2;
        ctx.Draw(pen, new EllipsePolygon(x + cornerRadius, y + cornerRadius, cornerSize, cornerSize));
        ctx.Draw(pen, new EllipsePolygon(x + w - cornerRadius, y + cornerRadius, cornerSize, cornerSize));
        ctx.Draw(pen, new EllipsePolygon(x + w - cornerRadius, y + h - cornerRadius, cornerSize, cornerSize));
        ctx.Draw(pen, new EllipsePolygon(x + cornerRadius, y + h - cornerRadius, cornerSize, cornerSize));
    }

    private void DrawRoundedBoardFrameWithShadow(IImageProcessingContext ctx, int width, int height, Color frameColor, int borderWidth, int cornerRadius, int shadowOffset)
    {
        // Рисуем тень
        var shadowX = shadowOffset / 2f;
        var shadowY = shadowOffset / 2f;
        var shadowW = width - shadowOffset;
        var shadowH = height - shadowOffset;
        var shadowColor = Color.FromRgba(0, 0, 0, 80);
        var shadowPen = new SolidPen(shadowColor, borderWidth + 2);
        
        // Тень - верхняя линия
        ctx.DrawLine(shadowPen, new PointF(shadowX + cornerRadius, shadowY), new PointF(shadowX + shadowW - cornerRadius, shadowY));
        // Тень - правая линия
        ctx.DrawLine(shadowPen, new PointF(shadowX + shadowW, shadowY + cornerRadius), new PointF(shadowX + shadowW, shadowY + shadowH - cornerRadius));
        // Тень - нижняя линия
        ctx.DrawLine(shadowPen, new PointF(shadowX + shadowW - cornerRadius, shadowY + shadowH), new PointF(shadowX + cornerRadius, shadowY + shadowH));
        // Тень - левая линия
        ctx.DrawLine(shadowPen, new PointF(shadowX, shadowY + shadowH - cornerRadius), new PointF(shadowX, shadowY + cornerRadius));
        
        // Тень - углы
        var shadowCornerSize = cornerRadius * 2;
        ctx.Draw(shadowPen, new EllipsePolygon(shadowX + cornerRadius, shadowY + cornerRadius, shadowCornerSize, shadowCornerSize));
        ctx.Draw(shadowPen, new EllipsePolygon(shadowX + shadowW - cornerRadius, shadowY + cornerRadius, shadowCornerSize, shadowCornerSize));
        ctx.Draw(shadowPen, new EllipsePolygon(shadowX + shadowW - cornerRadius, shadowY + shadowH - cornerRadius, shadowCornerSize, shadowCornerSize));
        ctx.Draw(shadowPen, new EllipsePolygon(shadowX + cornerRadius, shadowY + shadowH - cornerRadius, shadowCornerSize, shadowCornerSize));
        
        // Рисуем основную рамку
        DrawRoundedBoardFrame(ctx, width, height, frameColor, borderWidth, cornerRadius);
    }

}

