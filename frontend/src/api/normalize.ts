import type { ProductAvailability, ScanQrStatus } from './types';

/**
 * Бэкенд сериализует enum как числа (по умолчанию ASP.NET Core), поэтому
 * пришедшие с сервера значения могут быть числами или уже именами.
 * Эти функции приводят их к безопасным строковым литералам.
 */

const SCAN_STATUS_NAMES: readonly ScanQrStatus[] = [
    'Awarded',
    'AlreadyCompleted',
    'AttemptAlreadyRecorded',
    'PurchaseLimitReached',
    'QrUnavailable',
    'ActivityUnavailable',
];

const SCAN_STATUS_BY_INDEX: Readonly<Record<number, ScanQrStatus>> = Object.fromEntries(
    SCAN_STATUS_NAMES.map((name, index) => [index, name]),
) as Readonly<Record<number, ScanQrStatus>>;

export function toScanQrStatus(value: unknown, fallback: ScanQrStatus): ScanQrStatus {
    if (typeof value === 'string' && isScanQrStatus(value)) {
        return value;
    }
    if (typeof value === 'number') {
        return SCAN_STATUS_BY_INDEX[value] ?? fallback;
    }
    return fallback;
}

function isScanQrStatus(value: string): value is ScanQrStatus {
    return (SCAN_STATUS_NAMES as readonly string[]).includes(value);
}

// Порядок ДОЛЖЕН совпадать с C#-enum ProductAvailability (значение — индекс).
const AVAILABILITY_NAMES: readonly ProductAvailability[] = [
    'Available',
    'InsufficientPoints',
    'OutOfStock',
    'ActiveReservationExists',
    'PrizeAlreadyIssued',
    'Disabled',
    'NotStarted',
];

const AVAILABILITY_BY_INDEX: Readonly<Record<number, ProductAvailability>> = Object.fromEntries(
    AVAILABILITY_NAMES.map((name, index) => [index, name]),
) as Readonly<Record<number, ProductAvailability>>;

export function toProductAvailability(
    value: unknown,
    fallback: ProductAvailability,
): ProductAvailability {
    if (typeof value === 'string' && isProductAvailability(value)) {
        return value;
    }
    if (typeof value === 'number') {
        return AVAILABILITY_BY_INDEX[value] ?? fallback;
    }
    return fallback;
}

function isProductAvailability(value: string): value is ProductAvailability {
    return (AVAILABILITY_NAMES as readonly string[]).includes(value);
}