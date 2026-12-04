/**
 * Типы, выровненные по DTO бэкенда Quest.Api.
 *
 * Бэкенд использует ASP.NET Core по умолчанию (camelCase JSON), поэтому
 * поля приходят в camelCase. Enum'ы (ScanQrStatus / ProductAvailability)
 * приходят как ЧИСЛА (не зарегистрирован JsonStringEnumConverter), поэтому
 * мы нормализуем их через lookup-функции в `normalize.ts`.
 */

export type ScanQrStatus =
    | 'Awarded'
    | 'AlreadyCompleted'
    | 'AttemptAlreadyRecorded'
    | 'PurchaseLimitReached'
    | 'QrUnavailable'
    | 'ActivityUnavailable';

export type ProductAvailability =
    | 'Available'
    | 'InsufficientPoints'
    | 'OutOfStock'
    | 'ActiveReservationExists'
    | 'PrizeAlreadyIssued'
    | 'Disabled'
    /** Квоты на сегодня нет, но остатки заведены на будущие даты (выдача ещё не началась). */
    | 'NotStarted';

export interface RegisterRequest {
    launchParams: string;
}

/** Тело `POST /api/auth/guest` — вход браузерного игрока по профилю ВК. */
export interface GuestRegisterRequest {
    profile: string;
}

/** Ответ `POST /api/auth/register`. */
export interface RegisterResponse {
    accessToken: string;
    expiresAt: string;
    userId: number;
    vkUserId: number;
    balance: number;
    isNewUser: boolean;
    registeredAt: string;
}

/** Элемент истории начислений. */
export interface AccrualItemResponse {
    activityId: number;
    activityName: string;
    points: number;
    createdAt: string;
}

/** Ответ `GET /api/players/me`. */
export interface PlayerResponse {
    userId: number;
    vkUserId: number;
    balance: number;
    prizeIssued: boolean;
    accruals: AccrualItemResponse[];
}

/** Тело `POST /api/activities/scan`. */
export interface ScanQrRequest {
    qrToken: string;
}

/** Ответ `POST /api/activities/scan`. */
export interface ScanQrResponse {
    success: boolean;
    status: ScanQrStatus;
    message: string;
    pointsAwarded: number;
    newBalance: number;
    activityId: number | null;
    activityName: string | null;
}

/** Элемент списка `GET /api/activities` — доступное (невыполненное) задание. */
export interface ActivityListItemResponse {
    id: number;
    name: string;
    /** Краткое описание задания; может отсутствовать. */
    description: string | null;
    /** Зона/локация проведения; может отсутствовать. */
    location: string | null;
    points: number;
    /** Стабильный код типа активности (single, claw, purchase, photo). */
    activityTypeCode: string;
    /** Внешняя ссылка, если задание требует перехода (например, MAX). */
    linkUrl: string | null;
}

/** Элемент каталога `GET /api/products`. */
export interface ProductResponse {
    id: number;
    name: string;
    photoUrl: string | null;
    sku: string;
    category: string;
    requiredLevel: number;
    availability: ProductAvailability;
    /** Галерея вариантов дизайна (относительные пути вида /gifts/badges/1.jpg). */
    images: string[];
}

/** Тело `POST /api/reservations`. */
export interface CreateReservationRequest {
    productId: number;
}

/** Ответ `GET /api/reservations/me` (или 204) / `POST /api/reservations`. */
export interface ReservationResponse {
    reservationId: number;
    productId: number;
    productName: string;
    bookingCode: string;
    expiresAt: string;
    status: string;
}

/**
 * Ошибка API, приведённая к типу из ProblemDetails.
 * Бэкенд (ApiExceptionHandler) возвращает { title, status, code, traceId }.
 */
export interface ProblemDetails {
    title?: string;
    status?: number;
    code?: string;
    traceId?: string;
}

export interface ApiError {
    /** HTTP статус, если запрос вообще дошёл до сервера. */
    status: number | null;
    /** Код бизнес-конфликта из ProblemDetails (напр. `insufficient_points`). */
    code?: string;
    /** Человекочитаемое сообщение. */
    message: string;
    /** Сырой ответ, если JSON не разобран. */
    details?: ProblemDetails;
}