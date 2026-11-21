using Quest.Contracts.Responses;
using Quest.Dal.Contexts.Quest.Entities;
using Quest.Domain.Dtos;

namespace Quest.Api.Mappers;

public static class ProductMapper
{
    public static ProductResponse ToResponse(this ProductDto dto, bool isAvailable) =>
        new(dto.Id, dto.Name, dto.PhotoUrl, dto.Sku, dto.Category, dto.RequiredLevel, isAvailable);

    public static ProductResponse ToResponse(Product product, string category, int requiredLevel, bool isAvailable) =>
        new(product.Id, product.Name, product.PhotoUrl, product.Sku, category, requiredLevel, isAvailable);
}