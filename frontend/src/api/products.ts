import { apiRequest } from './client';
import { endpoints } from './endpoints';
import { toProductAvailability } from './normalize';
import type { ProductResponse } from './types';

/** GET /api/products — каталог подарков с доступностью и галереей. */
export async function getProducts(signal?: AbortSignal): Promise<ProductResponse[]> {
    const raw = await apiRequest<ProductResponse[]>(endpoints.products.getAll, { signal });
    return raw.map((p) => ({
        ...p,
        availability: toProductAvailability(p.availability, 'Disabled'),
        // Обратная совместимость: старый бэкенд отдаёт только photoUrl.
        images: Array.isArray(p.images)
            ? p.images.filter((src): src is string => typeof src === 'string' && src.trim() !== '')
            : p.photoUrl
                ? [p.photoUrl]
                : [],
    }));
}