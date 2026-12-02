using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Quest.Api.Infrastructure;
using Quest.Api.Security;
using Quest.Common.Abstractions;
using Quest.Common.Configurations;
using Quest.Dal.Contexts.Quest;
using Quest.Domain.Security;
using Quest.Domain.Services;

var builder = WebApplication.CreateBuilder(args);

var services = builder.Services;

// DbContext
var connectionString = builder.Configuration.GetConnectionString("Quest")
    ?? throw new InvalidOperationException("Connection string 'Quest' is not configured.");
services.AddDbContext<QuestContext>(options => options.UseNpgsql(connectionString));

// Options
services.Configure<VkOptions>(builder.Configuration.GetSection(VkOptions.SectionName));
services.Configure<ReservationExpirationOptions>(
    builder.Configuration.GetSection(ReservationExpirationOptions.SectionName));

// VK bot infrastructure (options, typed client, handler, inbox worker)
services.AddVkBot(builder.Configuration);

var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? new JwtOptions();

// Fail fast: без ключа подписи выдача JWT падает в рантайме (ArgumentNullException в Encoding.GetBytes).
// Проверяем на старте, чтобы не ловить 500 при регистрации игрока.
if (string.IsNullOrWhiteSpace(jwt.Issuer)
    || string.IsNullOrWhiteSpace(jwt.Audience)
    || string.IsNullOrWhiteSpace(jwt.SigningKey))
{
    throw new InvalidOperationException(
        "JWT is not configured: задайте Jwt__Issuer, Jwt__Audience и Jwt__SigningKey " +
        "(в .env: JWT_ISSUER, JWT_AUDIENCE, JWT_SIGNING_KEY). SigningKey обязателен.");
}

if (Encoding.UTF8.GetByteCount(jwt.SigningKey) < 16)
{
    throw new InvalidOperationException("Jwt__SigningKey слишком короткий (нужно ≥16 байт, рекомендуется ≥32).");
}

// Регистрируем опции в DI: без этого IOptions<JwtOptions> в PlayerTokenService
// возвращал дефолтный объект с SigningKey == null (падение при выдаче токена).
services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.SectionName));

// Common
services.AddSingleton<IClock, SystemClock>();

// Current user + token service
services.AddHttpContextAccessor();
services.AddScoped<ICurrentUser, HttpCurrentUser>();
services.AddScoped<IPlayerTokenService, PlayerTokenService>();

// Auth
services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

services.AddAuthorization(options =>
{
    options.AddPolicy(AuthPolicies.Player, policy =>
    {
        policy.RequireAuthenticatedUser();
        policy.RequireClaim("token_type", "player");
    });
});

// Domain services
services.AddScoped<IVkAuthService, VkAuthService>();
services.AddScoped<IQrService, QrService>();
services.AddScoped<IUserService, UserService>();
services.AddScoped<IAccrualService, AccrualService>();
services.AddScoped<IActivityService, ActivityService>();
services.AddScoped<IProductService, ProductService>();
services.AddScoped<IStockService, StockService>();
services.AddScoped<IReservationService, ReservationService>();
services.AddScoped<IIssuanceService, IssuanceService>();
services.AddScoped<IAuditService, AuditService>();
services.AddScoped<IReportService, ReportService>();
services.AddScoped<IStaffAccessService, StaffAccessService>();
services.AddScoped<IPinVerifier, PinVerifier>();
services.AddScoped<IStaffAdministrationService, StaffAdministrationService>();
services.AddScoped<IActivityAdministrationService, ActivityAdministrationService>();
services.AddScoped<IStockAdministrationService, StockAdministrationService>();
services.AddScoped<IIssuanceAdministrationService, IssuanceAdministrationService>();
services.AddScoped<IPlayerAdministrationService, PlayerAdministrationService>();
services.AddSingleton<IBookingQrPayloadBuilder, BookingQrPayloadBuilder>();

// FluentValidation
services.AddValidatorsFromAssembly(typeof(Program).Assembly);

// Controllers + Swagger
services.AddControllers();
services.AddEndpointsApiExplorer();
services.AddSwaggerGen();

// Периодическое истечение просроченных броней.
services.AddHostedService<ReservationExpirationHostedService>();

var app = builder.Build();

// Применение миграций при старте.
await using (var scope = app.Services.CreateAsyncScope())
{
    var db = scope.ServiceProvider.GetRequiredService<QuestContext>();
    await db.Database.MigrateAsync();
}

app.UseExceptionHandler(builder =>
{
    builder.Run(ApiExceptionHandler.HandleAsync);
});

// За nginx (reverse proxy) приложение получает X-Forwarded-Proto/Host/For.
// Без этого UseHttpsRedirection и генерация абсолютных URL работают некорректно.
app.UseForwardedHeaders(new ForwardedHeadersOptions
{
    ForwardedHeaders = ForwardedHeaders.XForwardedFor
        | ForwardedHeaders.XForwardedProto
        | ForwardedHeaders.XForwardedHost,
    // nginx работает в docker-сети, его адрес заранее неизвестен: очищаем
    // KnownIPNetworks/KnownProxies, чтобы доверять заголовкам от прокси в сети контейнера.
    KnownIPNetworks = { },
    KnownProxies = { }
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Health-эндпоинт для docker healthcheck (см. docker-compose.yml).
// Отдаёт 200, если приложение запустилось и доступно по HTTP.
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Редирект на HTTPS, кроме /health (docker healthcheck ходит по http на 8080).
app.UseWhen(
    ctx => !ctx.Request.Path.StartsWithSegments("/health"),
    branch => branch.UseHttpsRedirection());

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program
{
}
