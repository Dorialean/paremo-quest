import { apiRequest } from './client';
import { endpoints } from './endpoints';
import { toProductAvailability } from './normalize';
import type { ProductResponse } from './types';

/** GET /api/products — каталог подарков с доступностью. */
export async function getProducts(signal?: AbortSignal): Promise<ProductResponse[]> {
    const raw = await apiRequest<ProductResponse[]>(endpoints.products.getAll, { signal });
    return raw.map((p) => ({
        ...p,
        availability: toProductAvailability(p.availability, 'Disabled'),
    }));
}