using Quest.Contracts.Responses;
using Quest.Domain.Dtos;

namespace Quest.Api.Mappers;

public static class ReservationMapper
{
    public static ReservationResponse ToResponse(this ReservationDto dto) =>
        new(dto.Id, dto.ProductId, dto.ProductName, dto.BookingCode, dto.ExpiresAt, dto.Status);
}