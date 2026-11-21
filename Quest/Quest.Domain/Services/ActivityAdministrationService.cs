using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;

namespace Quest.Domain.Services;

/// <summary>Администрирование активностей и их QR-кодов.</summary>
public sealed class ActivityAdministrationService(
    QuestContext context,
    IAuditService audit,
    IStaffAccessService staffAccess) : IActivityAdministrationService
{
    public async Task<IReadOnlyList<ActivityAdminDto>> GetActivitiesAsync(CancellationToken ct)
    {
        return await context.Activities
            .AsNoTracking()
            .Include(a => a.ActivityType)
            .Include(a => a.Zone)
            .OrderBy(a => a.ZoneId)
            .ThenBy(a => a.Id)
            .Select(a => new ActivityAdminDto(
                a.Id,
                a.Name,
                a.Points,
                a.ActivityType.Code,
                a.Enabled,
                a.ZoneId,
                a.Zone.Name))
            .ToListAsync(ct);
    }

    public async Task SetActivityPointsAsync(int administratorUserId, int activityId, int points, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        if (points < 0)
        {
            throw new DomainException("Баллы не могут быть отрицательными.", "invalid_points");
        }

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var activity = await LoadActivityAsync(activityId, ct);
            var oldPoints = activity.Points;
            activity.Points = points;

            audit.Add(administratorUserId, "activity.points_change", nameof(Activity), activity.Id, oldPoints, points, null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task SetActivityEnabledAsync(int administratorUserId, int activityId, bool enabled, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var activity = await LoadActivityAsync(activityId, ct);
            var oldEnabled = activity.Enabled;
            activity.Enabled = enabled;

            audit.Add(administratorUserId, "activity.enabled_change", nameof(Activity), activity.Id, oldEnabled, enabled, null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<QrCodeViewDto> CreateQrAsync(int administratorUserId, int activityId, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var activity = await LoadActivityAsync(activityId, ct);
            var qr = new QrCode
            {
                ActivityId = activityId,
                Token = GenerateOpaqueToken(),
                Enabled = true
            };

            context.QrCodes.Add(qr);
            audit.Add(administratorUserId, "qr.create", nameof(QrCode), 0, null, qr.Token, null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return new QrCodeViewDto(qr.Id, activity.Id, activity.Name, qr.Token);
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task DisableQrAsync(int administratorUserId, int qrCodeId, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var qr = await context.QrCodes
                .Include(q => q.Activity)
                .FirstOrDefaultAsync(q => q.Id == qrCodeId, ct)
                ?? throw new NotFoundException(nameof(QrCode), qrCodeId);

            if (!qr.Enabled)
            {
                await transaction.CommitAsync(ct);
                return;
            }

            qr.Enabled = false;
            audit.Add(administratorUserId, "qr.disable", nameof(QrCode), qr.Id, true, false, null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    public async Task<QrCodeViewDto> ReissueQrAsync(int administratorUserId, int activityId, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var activity = await LoadActivityAsync(activityId, ct);

            // Отключаем все старые активные QR для этой активности.
            var oldActive = await context.QrCodes
                .Where(q => q.ActivityId == activityId && q.Enabled)
                .ToListAsync(ct);

            foreach (var old in oldActive)
            {
                old.Enabled = false;
            }

            var qr = new QrCode
            {
                ActivityId = activityId,
                Token = GenerateOpaqueToken(),
                Enabled = true
            };

            context.QrCodes.Add(qr);
            audit.Add(administratorUserId, "qr.reissue", nameof(QrCode), activity.Id, oldActive.Count, 1, null);

            await context.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);

            return new QrCodeViewDto(qr.Id, activity.Id, activity.Name, qr.Token);
        }
        catch (DomainException)
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
        catch
        {
            await transaction.RollbackAsync(ct);
            throw;
        }
    }

    private async Task<Activity> LoadActivityAsync(int activityId, CancellationToken ct) =>
        await context.Activities
            .Include(a => a.ActivityType)
            .FirstOrDefaultAsync(a => a.Id == activityId, ct)
        ?? throw new NotFoundException(nameof(Activity), activityId);

    private async Task RequireAdministratorAsync(int administratorUserId, CancellationToken ct)
    {
        var vkId = await context.Users
            .Where(u => u.Id == administratorUserId)
            .Select(u => (long?)u.VkId)
            .FirstOrDefaultAsync(ct);

        if (vkId is null)
        {
            throw new DomainException("Администратор не найден.", "forbidden");
        }

        await staffAccess.RequireRoleAsync(vkId.Value, [RoleIds.Administrator], ct);
    }

    private static string GenerateOpaqueToken()
    {
        var bytes = new byte[32];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}