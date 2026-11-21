/**
 * Префикс совпадает с backend (Quest/Quest.Domain/Services/IBookingQrPayloadBuilder.cs):
 * `paremo-booking:<code>`.
 */
export const BOOKING_PREFIX = 'paremo-booking:';

/**
 * Строит содержимое QR брони клиентски из кода брони так же, как это делает
 * бэкенд (BookingQrPayloadBuilder.Build).
 */
export function buildBookingQrPayload(bookingCode: string): string {
    const code = bookingCode.trim();
    if (code.startsWith(BOOKING_PREFIX)) {
        return code;
    }
    return `${BOOKING_PREFIX}${code}`;
}