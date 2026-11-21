using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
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
    ?? throw new InvalidOperationException("JWT section is not configured.");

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

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();

public partial class Program
{
}
