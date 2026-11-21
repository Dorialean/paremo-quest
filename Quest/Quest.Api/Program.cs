using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Quest.Api.Infrastructure;
using Quest.Common.Abstractions;
using Quest.Common.Configurations;
using Quest.Dal.Contexts.Quest;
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

// Common
services.AddSingleton<IClock, SystemClock>();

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
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program
{
}
