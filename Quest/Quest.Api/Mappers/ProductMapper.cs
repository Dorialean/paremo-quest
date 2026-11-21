using Quest.Contracts.Responses;
using Quest.Domain.Dtos;

namespace Quest.Api.Mappers;

public static class ProductMapper
{
    public static ProductResponse ToResponse(this ProductDto dto) =>
        new(dto.Id, dto.Name, dto.PhotoUrl, dto.Sku, dto.Category, dto.RequiredLevel, dto.Availability);
}