using Microsoft.EntityFrameworkCore;
using Quest.Common.Abstractions;
using Quest.Contracts.Responses;
using Quest.Dal.Contexts.Quest;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;

namespace Quest.Domain.Services;

public sealed class ProductService(QuestContext context, IClock clock) : IProductService
{
    public async Task<IReadOnlyList<ProductDto>> GetCatalogAsync(int userId, CancellationToken cancellationToken = default)
    {
        var user = await context.Users
            .AsNoTracking()
            .FirstAsync(u => u.Id == userId, cancellationToken);

        var today = clock.MoscowToday;

        var stocks = await context.DailyStocks
            .AsNoTracking()
            .Where(d => d.Date == today)
            .ToDictionaryAsync(d => d.ProductId, cancellationToken);

        // Есть ли остатки на будущие даты: если на сегодня квоты нет, но на
        // будущее она заведена — выдача ещё не началась (NotStarted),
        // а не «закончился» (OutOfStock).
        var productsWithFutureStock = (await context.DailyStocks
                .AsNoTracking()
                .Where(d => d.Date > today)
                .Select(d => d.ProductId)
                .Distinct()
                .ToListAsync(cancellationToken))
            .ToHashSet();

        // Типы товаров, которые пользователь уже получил (выдача Issued). На каждый тип —
        // не более одного подарка: значок, браслет, фигурка и т.д. по одному разу.
        var issuedTypeIds = (await context.Issuances
                .AsNoTracking()
                .Where(i => i.UserId == userId && i.Status == IssuanceStatus.Issued)
                .Select(i => i.Product.ProductTypeId)
                .Distinct()
                .ToListAsync(cancellationToken))
            .ToHashSet();

        // Активная бронь пользователя — он уже «держить» один подарок.
        var activeReservation = await context.Reservations
            .AsNoTracking()
            .AnyAsync(r => r.UserId == userId && r.Status == ReservationStatus.Active, cancellationToken);

        var products = await context.Products
            .AsNoTracking()
            .Include(p => p.ProductType)
            .ToListAsync(cancellationToken);

        var result = new List<ProductDto>(products.Count);
        foreach (var product in products)
        {
            if (issuedTypeIds.Contains(product.ProductTypeId))
            {
                result.Add(ToDto(product, ProductAvailability.PrizeAlreadyIssued));
                continue;
            }

            if (activeReservation)
            {
                result.Add(ToDto(product, ProductAvailability.ActiveReservationExists));
                continue;
            }

            // Сначала проверяем порог баллов: если их не хватает, показываем именно
            // «Недостаточно баллов», а не «Закончился», даже когда остаток тоже нулевой.
            if (product.ProductType.RequiredLevel > user.Balance)
            {
                result.Add(ToDto(product, ProductAvailability.InsufficientPoints));
                continue;
            }

            if (!stocks.TryGetValue(product.Id, out var stock))
            {
                // Квоты на сегодня нет вовсе.
                result.Add(ToDto(
                    product,
                    productsWithFutureStock.Contains(product.Id)
                        ? ProductAvailability.NotStarted
                        : ProductAvailability.OutOfStock));
                continue;
            }

            if (stock.Quota - stock.Reserved - stock.Issued <= 0)
            {
                result.Add(ToDto(product, ProductAvailability.OutOfStock));
                continue;
            }

            result.Add(ToDto(product, ProductAvailability.Available));
        }

        return result;
    }

    private static ProductDto ToDto(Product product, ProductAvailability availability) =>
        new(
            product.Id,
            product.Name,
            product.PhotoUrl,
            product.Sku,
            product.ProductTypeId,
            product.ProductType.Name,
            product.ProductType.RequiredLevel,
            availability,
            product.Images);
}