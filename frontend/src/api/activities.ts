import { apiRequest } from './client';
import { endpoints } from './endpoints';
import { toScanQrStatus } from './normalize';
import type { ScanQrRequest, ScanQrResponse } from './types';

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