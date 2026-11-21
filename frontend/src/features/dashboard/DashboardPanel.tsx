import { useCallback, useEffect, useRef, useState } from 'react';
import { Banner, Cell, Group, SimpleCell } from '@vkontakte/vkui';
import { getMe } from '../../api/players';
import type { ApiError, PlayerResponse } from '../../api/types';
import { formatDateTime, pluralPoints } from '../../shared/format';
import { ErrorPlaceholder } from '../../components/ErrorPlaceholder';
import { LoadingPlaceholder } from '../../components/LoadingPlaceholder';

type LoadState = 'loading' | 'ready' | 'error';

export function DashboardPanel() {
    const [state, setState] = useState<LoadState>('loading');
    const [player, setPlayer] = useState<PlayerResponse | null>(null);
    const [error, setError] = useState<ApiError | null>(null);
    const abortRef = useRef<AbortController | null>(null);

    const load = useCallback(async () => {
        abortRef.current?.abort();
        const controller = new AbortController();
        abortRef.current = controller;

        setState('loading');
        setError(null);

        try {
            const data = await getMe(controller.signal);
            setPlayer(data);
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

    if (state === 'loading') {
        return <LoadingPlaceholder text="Загружаем профиль…" />;
    }

    if (state === 'error') {
        return <ErrorPlaceholder error={error} onRetry={load} />;
    }

    if (!player) {
        return null;
    }

    const balance = player.balance;
    const hasPrize = player.prizeIssued;
    const accruals = player.accruals ?? [];

    return (
        <>
            <Group header="Баланс">
                <Banner
                    mode="tint"
                    header={`${balance} ${pluralPoints(balance)}`}
                    subheader={hasPrize ? 'Приз уже получен 🎁' : 'Накопите баллы и обменяйте на подарки в магазине'}
                />
            </Group>

            <Group header="История начислений">
                {accruals.length === 0 ? (
                    <SimpleCell multiline>Пока нет начислений. Сканируйте QR-коды заданий!</SimpleCell>
                ) : (
                    accruals.map((item) => (
                        <Cell
                            key={item.activityId}
                            subtitle={`${formatDateTime(item.createdAt)} · ${item.activityName}`}
                            after={`+${item.points} ${pluralPoints(item.points)}`}
                        >
                            {item.activityName}
                        </Cell>
                    ))
                )}
            </Group>
        </>
    );
}