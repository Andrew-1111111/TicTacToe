using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;
using System.Threading.RateLimiting;
using TicTacToe.Data;
using TicTacToe.Middleware;
using TicTacToe.Services;

var builder = WebApplication.CreateBuilder(args);

// Возможность расширить (в будущем) пропускную способность ThreadPool (выставлено значение: по умолчанию)
const int ratio = 1;
ThreadPool.GetAvailableThreads(out var workerThreads, out var completionPortThreads);
ThreadPool.SetMaxThreads(workerThreads * ratio, completionPortThreads * ratio);

// Добавляем сервисы
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TicTacToe Telegram Bot API",
        Version = "v1",
        Description = "API для Telegram-бота игры Крестики-нолики"
    });
});

// Вводим Rate Limit для защиты от перегрузки по колл-ву запросов
builder.Services.AddRateLimiter(options =>
{
    // HTTP код ошибки, которая возвращается клиенту при превышении колл-ва запросов
    options.RejectionStatusCode = 429;
    
    // Глобальное ограничение по запросам применяется для каждого IP адреса
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            httpContext.Connection.RemoteIpAddress!.ToString(),
            partition => new FixedWindowRateLimiterOptions
            {
                AutoReplenishment = true,           // FixedWindowRateLimiter будем автоматически обновлять счетчики
                PermitLimit = 100,                  // Максимум колл-во запросов
                QueueLimit = 0,                     // Отключаем механизм очередей (если он включен, API не выдает HTTP ошибку,
                                                    // запросы ожидают находясь в очередях)
                Window = TimeSpan.FromSeconds(15)   // Таймаут, на который блокируется подключение
            }));
});

// Настройка базы данных SQLite
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

// Регистрация сервисов
builder.Services.AddScoped<GameService>();
builder.Services.AddSingleton<PromoCodeService>();
builder.Services.AddSingleton<ImageGenerationService>();
// TelegramBotService не требует GameService в конструкторе, получает через scope
builder.Services.AddHostedService<TelegramBotService>();

// Логирование
builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var app = builder.Build();

// Промежуточное ПО для глобальной обработки ошибок (должно быть первым)
app.UseMiddleware<GlobalExceptionHandlingMiddleware>();

// Настройка конвейера HTTP запросов
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(c =>
    {
        c.SwaggerEndpoint("/swagger/v1/swagger.json", "TicTacToe API v1");
        c.RoutePrefix = string.Empty; // Swagger UI будет доступен по корневому пути
    });
}

app.UseHttpsRedirection();

// Применяем Rate Limiter
app.UseRateLimiter();

app.UseAuthorization();
app.MapControllers();

// Создание базы данных при запуске
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    try
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        context.Database.EnsureCreated();
        Console.WriteLine("База данных инициализирована успешно.");
    }
    catch (Exception ex)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogError(ex, "Ошибка при инициализации базы данных");
    }
}

app.Run();
