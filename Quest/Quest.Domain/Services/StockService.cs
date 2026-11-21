using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Domain.Services;

public sealed class StockService(QuestContext context) : IStockService
{
    public async Task<DailyStock> GetOrCreateDailyStockAsync(int productId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var stock = await context.DailyStocks
            .FirstOrDefaultAsync(d => d.ProductId == productId && d.Date == date, cancellationToken);

        if (stock is not null)
        {
            return stock;
        }

        var created = new DailyStock
        {
            ProductId = productId,
            Date = date,
            Quota = 0,
            Reserved = 0,
            Issued = 0
        };

        context.DailyStocks.Add(created);
        await context.SaveChangesAsync(cancellationToken);

        return created;
    }

    public async Task<bool> HasAvailabilityAsync(int productId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var stock = await context.DailyStocks
            .FirstOrDefaultAsync(d => d.ProductId == productId && d.Date == date, cancellationToken);

        return stock is not null && stock.Quota - stock.Reserved - stock.Issued > 0;
    }
}