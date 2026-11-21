using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public sealed class ProductService : IProductService
{
    private readonly QuestContext _context;
    private readonly IClock _clock;

    public ProductService(QuestContext context, IClock clock)
    {
        _context = context;
        _clock = clock;
    }

    public async Task<IReadOnlyList<ProductDto>> GetAvailableForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await _context.Users.FirstAsync(u => u.Id == userId, cancellationToken);
        var today = _clock.MoscowToday;

        // Пользователь уже получил приз — магазин закрыт.
        if (user.PrizeIssued)
        {
            return [];
        }

        var stocks = await _context.DailyStocks
            .AsNoTracking()
            .Where(d => d.Date == today)
            .ToListAsync(cancellationToken);

        var products = await _context.Products
            .AsNoTracking()
            .Include(p => p.ProductType)
            .ToListAsync(cancellationToken);

        var result = new List<ProductDto>(products.Count);
        foreach (var product in products)
        {
            var stock = stocks.FirstOrDefault(s => s.ProductId == product.Id);
            var available = stock is not null
                            && product.ProductType.RequiredLevel <= user.Balance
                            && stock.Quota - stock.Reserved - stock.Issued > 0;

            result.Add(new ProductDto(
                product.Id,
                product.Name,
                product.PhotoUrl,
                product.Sku,
                product.ProductTypeId,
                product.ProductType.Name,
                product.ProductType.RequiredLevel));
        }

        // Возвращаем товары, доступные по уровню, с признаком наличия остатка.
        return result
            .Where(p => p.RequiredLevel <= user.Balance)
            .ToList();
    }
}