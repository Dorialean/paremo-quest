using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;
using Quest.Domain.Exceptions;
using Quest.Domain.Security;

namespace Quest.Domain.Services;

/// <summary>Администрирование дневных остатков призов.</summary>
public sealed class StockAdministrationService(
    QuestContext context,
    IAuditService audit,
    IStaffAccessService staffAccess) : IStockAdministrationService
{
    public async Task<IReadOnlyList<DailyStockViewDto>> GetStocksAsync(DateOnly date, CancellationToken ct)
    {
        // Отображаем все продукты; для указанной даты берём существующий остаток либо нулевой.
        var products = await context.Products
            .AsNoTracking()
            .OrderBy(p => p.Id)
            .Select(p => new { p.Id, p.Name })
            .ToListAsync(ct);

        var stocks = await context.DailyStocks
            .AsNoTracking()
            .Where(d => d.Date == date)
            .OrderBy(d => d.ProductId)
            .ToDictionaryAsync(d => d.ProductId, ct);

        return products
            .Select(p =>
            {
                var exists = stocks.TryGetValue(p.Id, out var s);
                var quota = exists ? s!.Quota : 0;
                var reserved = exists ? s!.Reserved : 0;
                var issued = exists ? s!.Issued : 0;

                return new DailyStockViewDto(p.Id, p.Name, date, quota, reserved, issued, quota - reserved - issued);
            })
            .ToList();
    }

    public async Task SetQuotaAsync(int administratorUserId, int productId, DateOnly date, int newQuota, string reason, CancellationToken ct)
    {
        await RequireAdministratorAsync(administratorUserId, ct);

        await using var transaction = await context.Database.BeginTransactionAsync(ct);
        try
        {
            var productExists = await context.Products.AnyAsync(p => p.Id == productId, ct);
            if (!productExists)
            {
                throw new NotFoundException(nameof(Product), productId);
            }

            if (newQuota < 0)
            {
                throw new DomainException("Квота не может быть отрицательной.", "insufficient_quota");
            }

            var stock = await context.DailyStocks
                .FirstOrDefaultAsync(d => d.ProductId == productId && d.Date == date, ct);

            if (stock is null)
            {
                stock = new DailyStock
                {
                    ProductId = productId,
                    Date = date,
                    Quota = newQuota,
                    Reserved = 0,
                    Issued = 0
                };
                context.DailyStocks.Add(stock);

                audit.Add(administratorUserId, "stock.quota_change", nameof(DailyStock), 0, null, newQuota, reason);
            }
            else
            {
                if (newQuota < stock.Reserved + stock.Issued)
                {
                    throw new DomainException("Квота не может быть меньше уже использованных единиц.", "insufficient_quota");
                }

                var oldQuota = stock.Quota;
                stock.Quota = newQuota;

                audit.Add(administratorUserId, "stock.quota_change", nameof(DailyStock), stock.Id, oldQuota, newQuota, reason);
            }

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
}