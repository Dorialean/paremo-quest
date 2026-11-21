import { useCallback, useEffect, useRef, useState } from 'react';
import { Cell, Group, Placeholder, SimpleCell } from '@vkontakte/vkui';
import { QRCodeSVG } from 'qrcode.react';
import { getMyReservation } from '../../api/reservations';
import type { ApiError, ReservationResponse } from '../../api/types';
import { useCountdown } from '../../hooks/useCountdown';
import { formatCountdown } from '../../shared/format';
import { LoadingPlaceholder } from '../../components/LoadingPlaceholder';
import { ErrorPlaceholder } from '../../components/ErrorPlaceholder';
import { buildBookingQrPayload } from './bookingPayload';

export type ReservationStatus = 'loading' | 'active' | 'none' | 'error';

interface ReservationFlowProps {
    /** Колбэк о созданной/обновлённой броне (опционально). */
    onCreated?: (reservation: ReservationResponse) => void;
    /** Сигнал о необходимости перечитать бронь (актуально агрегатором store). */
    reloadKey: number;
}

/**
 * Показывает активную бронь (загружается при входе в магазин и сохраняется
 * между перезагрузками через GET /api/reservations/me на каждом монтировании),
 * QR-код, обратный отсчёт до ExpiresAt. Окончательное решение об истечении
 * принимает сервер.
 */
export function ReservationFlow({ onCreated, reloadKey }: ReservationFlowProps) {
    const [state, setState] = useState<ReservationStatus>('loading');
    const [reservation, setReservation] = useState<ReservationResponse | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
    const abortRef = useRef<AbortController | null>(null);

    const load = useCallback(async () => {
        abortRef.current?.abort();
        const controller = new AbortController();
        abortRef.current = controller;

        setState('loading');
        setError(null);

        try {
            const data = await getMyReservation(controller.signal);
            setReservation(data);
            if (data) {
                setState('active');
            } else {
                setState('none');
            }
        } catch (err) {
            if (err instanceof DOMException && err.name === 'AbortError') {
                return;
            }
            setError(err as ApiError);
            setState('error');
        }
    }, []);

    useEffect(() => {
        void load();
        return () => abortRef.current?.abort();
    }, [load, reloadKey]);

    // Сообщаем агрегатору о созданной/обновлённой броне.
    useEffect(() => {
        if (reservation && onCreated) {
            onCreated(reservation);
        }
    }, [reservation, onCreated]);

    if (state === 'loading') {
        return <LoadingPlaceholder text="Проверяем бронь…" />;
    }

    if (state === 'error') {
        return <ErrorPlaceholder error={error} onRetry={load} />;
    }

    if (state === 'none' || !reservation) {
        return (
            <Group>
                <Placeholder header="Брони нет">Выберите подарок в каталоге, чтобы забронировать его.</Placeholder>
            </Group>
        );
    }

    if (state === 'active') {
        const payload = buildBookingQrPayload(reservation.bookingCode);
        return (
            <ActiveReservation reservation={reservation} payload={payload} />
        );
    }

    return null;
}

function ActiveReservation({
    reservation,
    payload,
}: {
    reservation: ReservationResponse;
    payload: string;
}) {
    const msLeft = useCountdown(reservation.expiresAt);
    const countdown = formatCountdown(msLeft);
    const expired = msLeft <= 0;

    return (
        <Group header="Ваша бронь">
            <Cell subtitle={reservation.productName} after={countdown}>
                {expired ? 'Бронь истекла' : 'Действует до'}
            </Cell>
            <SimpleCell>
                <div style={{ display: 'flex', justifyContent: 'center', padding: 16 }}>
                    <QRCodeSVG value={payload} size={220} aria-label="QR-код брони" />
                </div>
            </SimpleCell>
            <SimpleCell multiline>
                Предъявите QR-код сотруднику на выдаче. Время указано ориентировочно — итоговое решение по
                брони принимает сервис.
            </SimpleCell>
        </Group>
    );
}