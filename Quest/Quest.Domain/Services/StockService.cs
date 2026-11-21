using Microsoft.EntityFrameworkCore;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;

namespace Quest.Domain.Services;

public sealed class StockService : IStockService
{
    private readonly QuestContext _context;

    public StockService(QuestContext context)
    {
        _context = context;
    }

    public async Task<DailyStock> GetOrCreateDailyStockAsync(int productId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var stock = await _context.DailyStocks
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

        _context.DailyStocks.Add(created);
        await _context.SaveChangesAsync(cancellationToken);

        return created;
    }

    public async Task<bool> HasAvailabilityAsync(int productId, DateOnly date, CancellationToken cancellationToken = default)
    {
        var stock = await _context.DailyStocks
            .FirstOrDefaultAsync(d => d.ProductId == productId && d.Date == date, cancellationToken);

        return stock is not null && stock.Quota - stock.Reserved - stock.Issued > 0;
    }
}