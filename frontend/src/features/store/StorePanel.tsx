import { useCallback, useEffect, useRef, useState } from 'react';
import { Alert, Button, Group, Placeholder, Snackbar } from '@vkontakte/vkui';
import {
    Icon24GiftOutline,
    Icon24BabyBottleOutline,
    Icon24Cards2Outline,
    Icon24CupOutline,
    Icon24PinOutline,
    Icon24StarsOutline,
} from '@vkontakte/icons';
import { getProducts } from '../../api/products';
import { createReservation } from '../../api/reservations';
import type { ApiError, ProductResponse } from '../../api/types';
import { pluralPoints } from '../../shared/format';
import { availabilityText, isAvailable, apiErrorText } from '../../shared/statusText';
import { usePlayer } from '../player/PlayerProvider';
import { ReservationFlow } from '../reservation/ReservationFlow';

type ListState = 'loading' | 'ready' | 'error';

/** Иконка подарка по SKU — визуальная иерархия без картинок. */
function productIcon(sku: string) {
    const prefix = sku.slice(0, 3).toUpperCase();
    switch (prefix) {
        case 'PIN':
            return <Icon24PinOutline />;
        case 'BRC':
            return <Icon24StarsOutline />;
        case 'KEY':
            return <Icon24GiftOutline />;
        case 'CRD':
            return <Icon24Cards2Outline />;
        case 'BTL':
            return <Icon24BabyBottleOutline />;
        default:
            return <Icon24CupOutline />;
    }
}

export function StorePanel() {
    const [state, setState] = useState<ListState>('loading');
    const [products, setProducts] = useState<ProductResponse[]>([]);
    const [error, setError] = useState<ApiError | null>(null);

    const [pendingProduct, setPendingProduct] = useState<ProductResponse | null>(null);
    const [booking, setBooking] = useState<'idle' | 'submitting'>('idle');
    const [flash, setFlash] = useState<string | null>(null);
    const [reloadReservation, setReloadReservation] = useState<number>(0);
    const abortRef = useRef<AbortController | null>(null);
    const { reload: reloadPlayer } = usePlayer();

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
            setReloadReservation((prev) => prev + 1);
            reloadPlayer();
            void load();
        } catch (err) {
            setFlash(apiErrorText(err as ApiError, 'Не удалось забронировать подарок.'));
            setPendingProduct(null);
        } finally {
            setBooking('idle');
        }
    }, [pendingProduct, load, reloadPlayer]);

    const closeFlash = useCallback(() => setFlash(null), []);

    if (state === 'error') {
        return (
            <Group>
                <Placeholder
                    header="Не удалось загрузить магазин"
                    action={
                        <Button size="l" onClick={load}>
                            Повторить
                        </Button>
                    }
                >
                    {apiErrorText(error)}
                </Placeholder>
            </Group>
        );
    }

    return (
        <Group className="pq-clean pq-screen">
            <ReservationFlow reloadKey={reloadReservation} />

            <div style={{ marginTop: 8, marginBottom: 8, fontWeight: 600, fontSize: 17 }}>
                Каталог подарков
            </div>

            {state === 'loading' ? (
                <>
                    <div className="pq-skeleton pq-skeleton--card" />
                    <div className="pq-skeleton pq-skeleton--card" />
                    <div className="pq-skeleton pq-skeleton--card" />
                </>
            ) : products.length === 0 ? (
                <div className="pq-card">
                    <div className="pq-card__row">
                        <div className="pq-card__icon">
                            <Icon24GiftOutline />
                        </div>
                        <div className="pq-card__body">
                            <div className="pq-card__title">Пока нет подарков</div>
                            <div className="pq-card__desc">Загляните позже.</div>
                        </div>
                    </div>
                </div>
            ) : (
                products.map((product) => {
                    const available = isAvailable(product.availability);
                    return (
                        <div className="pq-card" key={product.id}>
                            <div className="pq-card__row">
                                <div className="pq-card__icon">{productIcon(product.sku)}</div>
                                <div className="pq-card__body">
                                    <div className="pq-card__title">{product.name}</div>
                                    <div className="pq-card__desc">
                                        Нужно {product.requiredLevel} {pluralPoints(product.requiredLevel)} ·{' '}
                                        {availabilityText(product.availability)}
                                    </div>
                                </div>
                                <div className={`pq-badge ${available ? '' : 'pq-badge--muted'}`}>
                                    {product.requiredLevel} {pluralPoints(product.requiredLevel)}
                                </div>
                            </div>
                            {product.photoUrl ? (
                                <img
                                    src={product.photoUrl}
                                    alt={product.name}
                                    loading="lazy"
                                    style={{
                                        width: '100%',
                                        maxHeight: 180,
                                        objectFit: 'cover',
                                        borderRadius: 12,
                                        marginTop: 12,
                                    }}
                                />
                            ) : null}
                            <div style={{ marginTop: 12 }}>
                                <Button
                                    size="l"
                                    stretched
                                    mode={available ? 'primary' : 'secondary'}
                                    disabled={!available || booking === 'submitting'}
                                    onClick={() => setPendingProduct(product)}
                                >
                                    {available ? 'Забронировать' : availabilityText(product.availability)}
                                </Button>
                            </div>
                        </div>
                    );
                })
            )}

            {pendingProduct ? (
                <Alert
                    actions={[
                        { title: 'Отмена', mode: 'cancel' },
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
        </Group>
    );
}
