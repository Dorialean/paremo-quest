import type { ApiError, ProblemDetails } from './types';

/**
 * HTTP-клиент: добавляет `Authorization: Bearer <jwt>` ко всем запросам и
 * приводит ошибки к { status, code, message } из ProblemDetails
 * (см. Quest/Quest.Api/Infrastructure/ApiExceptionHandler.cs).
 */

/** Поставщик текущего JWT. Устанавливается AuthProvider'ом. */
let currentToken: string | null = null;

/** Колбэк для обработки 401 (пере-регистрация через валидный launch params). */
let onUnauthorized: (() => void) | null = null;

export function setAccessToken(token: string | null): void {
    currentToken = token;
}

export function setUnauthorizedHandler(handler: (() => void) | null): void {
    onUnauthorized = handler;
}

export function getAccessToken(): string | null {
    return currentToken;
}

export interface RequestOptions {
    method?: 'GET' | 'POST' | 'PUT' | 'PATCH' | 'DELETE';
    body?: unknown;
    headers?: Record<string, string>;
    /** Аутентифицированный запрос (по умолчанию true). */
    auth?: boolean;
    signal?: AbortSignal;
}

/** Извлекает `code` из ProblemDetails-подобного ответа. */
export function extractApiError(raw: unknown, fallbackStatus: number | null): ApiError {
    if (isObject(raw) && typeof raw.code === 'string') {
        const details: ProblemDetails = {
            title: typeof raw.title === 'string' ? raw.title : undefined,
            status: typeof raw.status === 'number' ? raw.status : undefined,
            code: raw.code,
            traceId: typeof raw.traceId === 'string' ? raw.traceId : undefined,
        };
        return {
            status: details.status ?? fallbackStatus,
            code: details.code,
            message: details.title ?? `Ошибка запроса (${details.code}).`,
            details,
        };
    }
    return { status: fallbackStatus, message: 'Ошибка запроса.' };
}

export async function apiRequest<T>(
    url: string,
    options: RequestOptions = {},
): Promise<T> {
    const {
        method = 'GET',
        body,
        headers: extraHeaders,
        auth = true,
        signal,
    } = options;

    const headers: Record<string, string> = {
        Accept: 'application/json',
        ...extraHeaders,
    };

    if (body !== undefined && typeof body !== 'string') {
        headers['Content-Type'] = 'application/json';
    }

    const tokenAttached = Boolean(auth && currentToken);
    if (tokenAttached && currentToken) {
        headers['Authorization'] = `Bearer ${currentToken}`;
    }

    let isUnauthorized = false;

    try {
        const response = await fetch(url, {
            method,
            headers,
            signal,
            body: typeof body === 'string' ? body : body !== undefined ? JSON.stringify(body) : undefined,
        });

        if (response.status === 401) {
            isUnauthorized = true;
        }

        if (response.ok) {
            // 204 No Content (напр. GET /api/reservations/me без активной брони).
            if (response.status === 204) {
                return undefined as T;
            }
            return (await response.json()) as T;
        }

        let problem: unknown = null;
        try {
            problem = await response.json();
        } catch {
            problem = null;
        }

        throw extractApiError(problem, response.status);
    } catch (error) {
        if (isAbortError(error)) {
            // Отмена запроса не считается ошибкой приложения.
            throw error;
        }

        if (isUnauthorized && tokenAttached) {
            // Токен протух — просим AuthProvider пере-выполнить регистрацию.
            // Запрос без токена (ещё не авторизованы) не должен запускать
            // повторный логин — иначе получаем бесконечный цикл 401.
            onUnauthorized?.();
        }

        if (isApiError(error)) {
            throw error;
        }

        if (error instanceof TypeError) {
            // Сетевая ошибка / CORS.
            const apiError: ApiError = {
                status: null,
                message: 'Нет соединения с сервером. Проверьте сеть и попробуйте ещё раз.',
            };
            throw apiError;
        }

        throw error;
    }
}

function isApiError(error: unknown): error is ApiError {
    return isObject(error) && typeof error.message === 'string';
}

function isAbortError(error: unknown): boolean {
    return error instanceof DOMException && error.name === 'AbortError';
}

function isObject(value: unknown): value is Record<string, unknown> {
    return typeof value === 'object' && value !== null;
}