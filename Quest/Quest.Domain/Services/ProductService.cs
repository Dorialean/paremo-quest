using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Dal.Contexts.Quest;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public sealed class ProductService(QuestContext context, IClock clock) : IProductService
{
    public async Task<IReadOnlyList<ProductDto>> GetAvailableForUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users.FirstAsync(u => u.Id == userId, cancellationToken);
        var today = clock.MoscowToday;

        // Пользователь уже получил приз — магазин закрыт.
        if (user.PrizeIssued)
        {
            return [];
        }

        var stocks = await context.DailyStocks
            .AsNoTracking()
            .Where(d => d.Date == today)
            .ToListAsync(cancellationToken);

        var products = await context.Products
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