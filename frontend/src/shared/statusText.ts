import type { ApiError, ProductAvailability, ScanQrStatus } from '../api/types';
import { pluralPoints } from './format';

/** Человекочитаемые подписи по статусу сканирования (без парсинга русского текста). */
export function scanStatusText(status: ScanQrStatus, points: number): string {
    switch (status) {
        case 'Awarded':
            return `Начислено ${points} ${pluralPoints(points)}.`;
        case 'AlreadyCompleted':
            return 'Задание уже выполнено ранее.';
        case 'AttemptAlreadyRecorded':
            return 'Попытка уже засчитана.';
        case 'PurchaseLimitReached':
            return 'Достигнут лимит покупок на сегодня.';
        case 'QrUnavailable':
            return 'QR-код больше не доступен.';
        case 'ActivityUnavailable':
            return 'Задание в данный момент недоступно.';
    }
}

/** Итоговое сообщение по результату сканирования. */
export function scanOutcomeTitle(status: ScanQrStatus): string {
    return status === 'Awarded' ? 'Поздравляем!' : 'Не получилось';
}

/** Причина недоступности товара по ProductAvailability. */
export function availabilityText(availability: ProductAvailability): string {
    switch (availability) {
        case 'Available':
            return 'Доступен к бронированию';
        case 'InsufficientPoints':
            return 'Недостаточно баллов';
        case 'OutOfStock':
            return 'Закончился на сегодня';
        case 'NotStarted':
            return 'Ещё не началось — выдача с 3 декабря';
        case 'ActiveReservationExists':
            return 'У вас уже есть активная бронь';
        case 'PrizeAlreadyIssued':
            return 'Приз уже выдан';
        case 'Disabled':
            return 'Отключено';
    }
}

export function isAvailable(availability: ProductAvailability): boolean {
    return availability === 'Available';
}

/** Русский заголовок кода ошибки из ProblemDetails. */
export function apiErrorText(error: ApiError | null, fallback = 'Не удалось загрузить.'): string {
    if (!error) return fallback;
    if (error.code) {
        return problemCodeText(error.code) ?? error.message;
    }
    return error.message || fallback;
}

function problemCodeText(code: string): string | null {
    switch (code) {
        case 'insufficient_points':
            return 'Недостаточно баллов для покупки.';
        case 'active_reservation_exists':
            return 'У вас уже есть активная бронь.';
        case 'product_out_of_stock':
            return 'Подарок закончился.';
        case 'insufficient_level':
            return 'Недостаточный уровень.';
        case 'prize_already_issued':
            return 'Приз уже выдан.';
        case 'qr_unavailable':
            return 'QR-код недоступен.';
        case 'activity_already_completed':
            return 'Задание уже выполнено.';
        case 'purchase_limit_reached':
            return 'Достигнут лимит на сегодня.';
        case 'reservation_expired':
            return 'Бронь истекла.';
        case 'reservation_already_processed':
            return 'Бронь уже обработана.';
        case 'invalid_vk_signature':
            return 'Неверная подпись параметров запуска ВКонтакте.';
        case 'internal_error':
            return 'Внутренняя ошибка сервера. Попробуйте позже.';
        default:
            return null;
    }
}