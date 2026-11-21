import { apiRequest } from './client';
import { endpoints } from './endpoints';
import type { CreateReservationRequest, ReservationResponse } from './types';

/** GET /api/reservations/me — текущая бронь или null при 204 No Content. */
export async function getMyReservation(signal?: AbortSignal): Promise<ReservationResponse | null> {
    // Клиент возвращает `undefined` для 204; приводим к null.
    const result = await apiRequest<ReservationResponse | undefined>(endpoints.reservations.mine, {
        signal,
    });
    return result ?? null;
}

/** POST /api/reservations — создать бронь подарка. */
export async function createReservation(productId: number): Promise<ReservationResponse> {
    const request: CreateReservationRequest = { productId };
    return apiRequest<ReservationResponse>(endpoints.reservations.create, {
        method: 'POST',
        body: request,
    });
}