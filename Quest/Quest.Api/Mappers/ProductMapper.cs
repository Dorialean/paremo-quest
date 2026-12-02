using Quest.Contracts.Responses;
using Quest.Domain.Dtos;

namespace Quest.Api.Mappers;

public static class ProductMapper
{
    public static ProductResponse ToResponse(this ProductDto dto) =>
        new(
            dto.Id,
            dto.Name,
            dto.PhotoUrl,
            dto.Sku,
            dto.Category,
            dto.RequiredLevel,
            dto.Availability,
            // Обратная совместимость: если галереи нет, но есть одиночное фото —
            // отдаём его единственным элементом.
            dto.Images.Count > 0
                ? dto.Images
                : string.IsNullOrWhiteSpace(dto.PhotoUrl) ? [] : [dto.PhotoUrl]);
}