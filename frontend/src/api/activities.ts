import { apiRequest } from './client';
import { endpoints } from './endpoints';
import { toScanQrStatus } from './normalize';
import type { ActivityListItemResponse, ScanQrRequest, ScanQrResponse } from './types';

/** GET /api/activities — активные задания, которые игрок ещё не выполнил. */
export async function getAvailableActivities(
    signal?: AbortSignal,
): Promise<ActivityListItemResponse[]> {
    return apiRequest<ActivityListItemResponse[]>(endpoints.activities.available, { signal });
}

/** POST /api/activities/scan — начисление баллов за QR задания. */
export async function scanActivity(
    qrToken: string,
    signal?: AbortSignal,
): Promise<ScanQrResponse> {
    const request: ScanQrRequest = { qrToken };
    const raw = await apiRequest<ScanQrResponse>(endpoints.activities.scan, {
        method: 'POST',
        body: request,
        signal,
    });
    // Нормализуем числовой enum в строковый литерал.
    return {
        ...raw,
        status: toScanQrStatus(raw.status, 'QrUnavailable'),
    };
}