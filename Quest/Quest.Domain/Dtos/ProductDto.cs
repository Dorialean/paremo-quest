using Quest.Contracts.Responses;

namespace Quest.Domain.Dtos;

public sealed record ProductDto(
    int Id,
    string Name,
    string? PhotoUrl,
    string Sku,
    int ProductTypeId,
    string Category,
    int RequiredLevel,
    ProductAvailability Availability,
    IReadOnlyList<string> Images);