import { useCallback, useEffect, useRef, useState } from 'react';
import { Alert, Button, Card, Div, Group, Snackbar, SimpleCell } from '@vkontakte/vkui';
import { getProducts } from '../../api/products';
import { createReservation } from '../../api/reservations';
import type { ApiError, ProductResponse } from '../../api/types';
import { ErrorPlaceholder } from '../../components/ErrorPlaceholder';
import { LoadingPlaceholder } from '../../components/LoadingPlaceholder';
import { isAvailable, availabilityText, apiErrorText } from '../../shared/statusText';
import { pluralPoints } from '../../shared/format';
import { ReservationFlow } from '../reservation/ReservationFlow';

type ListState = 'loading' | 'ready' | 'error';

export function StorePanel() {
    const [state, setState] = useState<ListState>('loading');
    const [products, setProducts] = useState<ProductResponse[]>([]);
    const [error, setError] = useState<ApiError | null>(null);

    // Подтверждение брони.
    const [pendingProduct, setPendingProduct] = useState<ProductResponse | null>(null);
    const [booking, setBooking] = useState<'idle' | 'submitting'>('idle');
    const [flash, setFlash] = useState<string | null>(null);

    const [reloadReservation, setReloadReservation] = useState<number>(0);
    const abortRef = useRef<AbortController | null>(null);

    const load = useCallback(async () => {
        abortRef.current?.abort();
        const controller = new AbortController();
        abortRef.current = controller;

        setState('loading');
        setError(null);

        try {
            const data = await getProducts(controller.signal);
            setProducts(data);
            setState('ready');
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
    }, [load]);

    const handleConfirmBooking = useCallback(async () => {
        if (!pendingProduct) return;
        setBooking('submitting');
        try {
            await createReservation(pendingProduct.id);
            setFlash('Подарок забронирован!');
            setPendingProduct(null);
            // Обновляем доступность каталога и бронь.
            setReloadReservation((prev) => prev + 1);
            void load();
        } catch (err) {
            const apiError = err as ApiError;
            setFlash(apiErrorText(apiError, 'Не удалось забронировать подарок.'));
            setPendingProduct(null);
        } finally {
            setBooking('idle');
        }
    }, [pendingProduct, load]);

    const closeFlash = useCallback(() => setFlash(null), []);

    if (state === 'loading') {
        return <LoadingPlaceholder text="Загружаем магазин…" />;
    }

    if (state === 'error') {
        return <ErrorPlaceholder error={error} onRetry={load} />;
    }

    return (
        <>
            {/* Активная бронь — показываем всегда в начале магазина (после загрузки каталога). */}
            <ReservationFlow reloadKey={reloadReservation} />

            <Group header="Каталог подарков">
                {products.length === 0 ? (
                    <SimpleCell multiline>Пока нет доступных подарков.</SimpleCell>
                ) : (
                    products.map((product) => {
                        const available = isAvailable(product.availability);
                        return (
                            <Card key={product.id} mode="shadow" style={{ marginBottom: 12 }}>
                                <Div>
                                    {product.photoUrl ? (
                                        <img
                                            src={product.photoUrl}
                                            alt={product.name}
                                            style={{ width: '100%', maxHeight: 180, objectFit: 'cover', borderRadius: 8 }}
                                            loading="lazy"
                                        />
                                    ) : null}
                                    <div style={{ fontWeight: 600, marginTop: 8 }}>{product.name}</div>
                                    {/* requiredLevel — это порог баллов, а не «уровень» игрока:
                                        показываем понятную формулировку без дублирования названия категории. */}
                                    <SimpleCell disabled multiline>
                                        Нужно {product.requiredLevel} {pluralPoints(product.requiredLevel)}
                                    </SimpleCell>
                                    <SimpleCell disabled multiline>
                                        {availabilityText(product.availability)}
                                    </SimpleCell>
                                    <div style={{ marginTop: 8 }}>
                                        <Button
                                            size="l"
                                            stretched
                                            disabled={!available || booking === 'submitting'}
                                            onClick={() => setPendingProduct(product)}
                                        >
                                            {available ? 'Забронировать' : 'Недоступно'}
                                        </Button>
                                    </div>
                                </Div>
                            </Card>
                        );
                    })
                )}
            </Group>

            {pendingProduct ? (
                <Alert
                    actions={[
                        {
                            title: 'Отмена',
                            mode: 'cancel',
                        },
                        {
                            title: 'Забронировать',
                            mode: 'destructive',
                            action: () => {
                                void handleConfirmBooking();
                            },
                        },
                    ]}
                    header="Подтверждение брони"
                    text={`Забронировать «${pendingProduct.name}»?`}
                    onClose={() => setPendingProduct(null)}
                />
            ) : null}

            {flash ? (
                <Snackbar onClose={closeFlash} layout="vertical">
                    {flash}
                </Snackbar>
            ) : null}
        </>
    );
}