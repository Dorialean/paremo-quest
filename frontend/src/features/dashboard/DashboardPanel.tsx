import { useEffect, useState } from 'react';
import { Button, Group, Placeholder } from '@vkontakte/vkui';
import { Icon24HistoryBackwardOutline, Icon24StarsOutline } from '@vkontakte/icons';
import { formatDateTime, pluralPoints } from '../../shared/format';
import { apiErrorText } from '../../shared/statusText';
import { usePlayer } from '../player/PlayerProvider';
import { useScan } from '../activity-scan/ScanProvider';
import { HeroBalance } from './HeroBalance';
import { AvailableTasks } from './AvailableTasks';
import { ScanOverlay } from '../activity-scan/ScanOverlay';

/**
 * Главный экран «Задания»: Hero-блок с балансом, результат последнего скана,
 * список доступных заданий и история начислений.
 */
export function DashboardPanel() {
    const { state, player, error, reload } = usePlayer();
    const { phase, result, scan } = useScan();
    const [tasksReloadKey, setTasksReloadKey] = useState(0);

    // После успешного сканирования обновляем баланс, историю и список заданий,
    // чтобы выполненное задание сразу исчезло из «Доступных».
    useEffect(() => {
        if (phase === 'done' && result?.success) {
            reload();
            setTasksReloadKey((prev) => prev + 1);
        }
    }, [phase, result, reload]);

    const accruals = player?.accruals ?? [];

    if (state === 'error') {
        return (
            <Group>
                <HeroBalance />
                <Placeholder
                    header="Не удалось загрузить профиль"
                    action={
                        <Button size="l" onClick={reload}>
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
            <HeroBalance />
            <ScanOverlay />

            <div style={{ marginTop: 20, marginBottom: 8, fontWeight: 600, fontSize: 17 }}>
                Доступные задания
            </div>

            <AvailableTasks reloadKey={tasksReloadKey} onScan={() => void scan()} />

            <div style={{ marginTop: 20, marginBottom: 8, fontWeight: 600, fontSize: 17 }}>
                История начислений
            </div>

            {state === 'loading' ? (
                <>
                    <div className="pq-skeleton pq-skeleton--card" />
                    <div className="pq-skeleton pq-skeleton--card" />
                    <div className="pq-skeleton pq-skeleton--card" />
                </>
            ) : accruals.length === 0 ? (
                <div className="pq-card">
                    <div className="pq-card__row">
                        <div className="pq-card__icon">
                            <Icon24HistoryBackwardOutline />
                        </div>
                        <div className="pq-card__body">
                            <div className="pq-card__title">Пока пусто</div>
                            <div className="pq-card__desc">
                                Сканируйте QR-коды на зонах, чтобы получать баллы.
                            </div>
                        </div>
                    </div>
                </div>
            ) : (
                accruals.map((item, index) => (
                    <div className="pq-card" key={`${item.activityId}-${item.createdAt}-${index}`}>
                        <div className="pq-card__row">
                            <div className="pq-card__icon">
                                <Icon24StarsOutline />
                            </div>
                            <div className="pq-card__body">
                                <div className="pq-card__title">{item.activityName}</div>
                                <div className="pq-card__desc">{formatDateTime(item.createdAt)}</div>
                            </div>
                            <div className="pq-badge pq-badge--done">
                                +{item.points} {pluralPoints(item.points)}
                            </div>
                        </div>
                    </div>
                ))
            )}
        </Group>
    );
}
