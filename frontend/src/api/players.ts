import { apiRequest } from './client';
import { endpoints } from './endpoints';
import type { PlayerResponse } from './types';

/** GET /api/players/me — игрок, баланс, статус приза, история начислений. */
export function getMe(signal?: AbortSignal): Promise<PlayerResponse> {
    return apiRequest<PlayerResponse>(endpoints.players.me, { signal });
}