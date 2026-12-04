import { createContext, useCallback, useContext, useEffect, useRef, useState, type ReactNode } from 'react';
import { scanActivity } from '../../api/activities';
import type { ApiError, ScanQrResponse } from '../../api/types';
import { useAuth } from '../../auth';
import { openCodeReaderDetailed } from '../../vk/bridge';
import { scanQrInBrowser } from './browserQrScanner';
import { clearQrToken, readQrToken, storeQrToken, tokenFromScannedText } from './qrToken';

export type ScanPhase = 'idle' | 'reading' | 'scanning' | 'done' | 'network-error';

interface ScanContextValue {
    phase: ScanPhase;
    result: ScanQrResponse | null;
    error: ApiError | null;
    notice: string | null;
    /** Открыть нативный сканер VK и обработать считанный токен. */
    scan: () => Promise<void>;
    /** Повторить отправку последнего токена (сетевая ошибка). */
    retry: () => void;
    /** Сбросить результат (кнопка «Сканировать ещё»). */
    reset: () => void;
    dismissNotice: () => void;
}

const ScanContext = createContext<ScanContextValue | null>(null);

/**
 * Логика сканирования QR вынесена в провайдер, чтобы её могли запускать
 * и Hero-кнопка «Сканировать QR-код», и панель результата.
 */
export function ScanProvider({ children }: { children: ReactNode }) {
    const { session } = useAuth();
    // Браузерный (гостевой) игрок — нативного сканера VK нет.
    const isBrowserGuest = session?.kind === 'guest';
    const [phase, setPhase] = useState<ScanPhase>('idle');
    const [result, setResult] = useState<ScanQrResponse | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const pendingTokenRef = useRef<string | null>(null);
    const abortRef = useRef<AbortController | null>(null);

    const runScan = useCallback(async (token: string) => {
        abortRef.current?.abort();
        const controller = new AbortController();
        abortRef.current = controller;

        setPhase('scanning');
        setError(null);
        setResult(null);

        try {
            const response = await scanActivity(token, controller.signal);
            setResult(response);
            setPhase('done');
            clearQrToken();
        } catch (err) {
            if (err instanceof DOMException && err.name === 'AbortError') {
                return;
            }
            setError(err as ApiError);
            setPhase('network-error');
        }
    }, []);

    // Стартовый скан из deep-link (?qr= / #qr=): токен уже в sessionStorage.
    useEffect(() => {
        const token = readQrToken();
        if (!token) {
            return;
        }
        pendingTokenRef.current = token;

        const waitForAuth = async (): Promise<void> => {
            while (!window.__PAREVO_AUTHED__) {
                await new Promise((r) => setTimeout(r, 150));
            }
        };

        void waitForAuth().then(() => {
            if (abortRef.current?.signal.aborted) return;
            void runScan(token);
        });

        return () => abortRef.current?.abort();
    }, [runScan]);

    const handleScannedText = useCallback(
        async (rawText: string) => {
            const token = tokenFromScannedText(rawText);
            if (!token) {
                setNotice('В этом QR-коде нет кода задания.');
                setPhase('idle');
                return;
            }
            pendingTokenRef.current = token;
            storeQrToken(token);
            await runScan(token);
        },
        [runScan],
    );

    const handleBrowserScan = useCallback(async () => {
        const scanned = await scanQrInBrowser();
        if (scanned === null) {
            // Пользователь отменил сканирование.
            setPhase('idle');
            return;
        }
        await handleScannedText(scanned);
    }, [handleScannedText]);

    const scan = useCallback(async () => {
        setNotice(null);
        setPhase('reading');
        try {
            // В обычном мобильном браузере нативный сканер VK недоступен —
            // сразу открываем браузерный, не дожидаясь отказа Bridge.
            if (isBrowserGuest) {
                await handleBrowserScan();
                return;
            }

            const result = await openCodeReaderDetailed();

            switch (result.status) {
                case 'ok':
                    await handleScannedText(result.code);
                    return;
                case 'cancelled':
                    // Пользователь сам закрыл камеру — молчим.
                    setPhase('idle');
                    return;
                case 'unsupported':
                    // VK Bridge нет (Safari/Chrome) — запускаем браузерный сканер QR.
                    await handleBrowserScan();
                    return;
                case 'error':
                    // Нативный сканер не открылся (например, нет доступа к камере
                    // в настройках iPhone) — пробуем браузерный сканер.
                    await handleBrowserScan();
                    return;
            }
        } catch (err) {
            setNotice(`Не удалось открыть сканер: ${describeUnknown(err)}`);
            setPhase('idle');
        }
    }, [isBrowserGuest, handleScannedText, handleBrowserScan]);

    function describeUnknown(err: unknown): string {
        if (err instanceof Error) {
            return err.message || err.name;
        }
        try {
            return JSON.stringify(err);
        } catch {
            return String(err);
        }
    }

    const retry = useCallback(() => {
        const token = pendingTokenRef.current;
        if (token) {
            void runScan(token);
        }
    }, [runScan]);

    const reset = useCallback(() => {
        setPhase('idle');
        setResult(null);
        setError(null);
    }, []);

    const dismissNotice = useCallback(() => setNotice(null), []);

    return (
        <ScanContext.Provider value={{ phase, result, error, notice, scan, retry, reset, dismissNotice }}>
            {children}
        </ScanContext.Provider>
    );
}

export function useScan(): ScanContextValue {
    const context = useContext(ScanContext);
    if (!context) {
        throw new Error('useScan must be used within ScanProvider');
    }
    return context;
}
