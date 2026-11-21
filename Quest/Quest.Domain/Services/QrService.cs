using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;

namespace Quest.Domain.Services;

/// <summary>Работа с QR-кодами как непрозрачными токенами/ссылками. Медиа-контент (рендер QR) — не здесь.</summary>
public sealed class QrService : IQrService
{
    private readonly QuestContext _context;
    private readonly ILogger<QrService> _logger;

    public QrService(QuestContext context, ILogger<QrService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<string> CreateActivityQrAsync(int activityId, CancellationToken cancellationToken = default)
    {
        var activity = await _context.Activities
            .FirstOrDefaultAsync(a => a.Id == activityId, cancellationToken)
            ?? throw new NotFoundException(nameof(Activity), activityId);

        var token = GenerateOpaqueToken();
        var qr = new QrCode
        {
            ActivityId = activityId,
            Token = token,
            Enabled = true
        };

        _context.QrCodes.Add(qr);
        await _context.SaveChangesAsync(cancellationToken);

        return token;
    }

    public async Task<ActivityDto> ResolveActivityAsync(string token, CancellationToken cancellationToken = default)
    {
        var qr = await _context.QrCodes
            .Include(q => q.Activity)
            .FirstOrDefaultAsync(q => q.Token == token, cancellationToken);

        if (qr is null || !qr.Enabled)
        {
            throw new BusinessRuleException("QR-код недоступен. Обратитесь к сотруднику зоны.");
        }

        if (qr.ExpiresAt.HasValue && qr.ExpiresAt.Value < DateTime.UtcNow)
        {
            throw new BusinessRuleException("QR-код недоступен. Обратитесь к сотруднику зоны.");
        }

        var activity = qr.Activity;
        if (!activity.Enabled)
        {
            throw new BusinessRuleException("Задание недоступно.");
        }

        return new ActivityDto(
            activity.Id,
            activity.ZoneId,
            activity.ActivityTypeId,
            activity.Name,
            activity.Points,
            activity.Enabled,
            token);
    }

    private static string GenerateOpaqueToken()
    {
        var bytes = new byte[24];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}