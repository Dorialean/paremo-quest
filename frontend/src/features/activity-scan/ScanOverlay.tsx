import { Button, Snackbar } from '@vkontakte/vkui';
import { Icon28CheckCircleFill, Icon28ErrorCircleOutline } from '@vkontakte/icons';
import { pluralPoints } from '../../shared/format';
import { scanStatusText } from '../../shared/statusText';
import { usePlayer } from '../player/PlayerProvider';
import { useScan } from './ScanProvider';

/**
 * Результат сканирования: крупный экран успеха с начисленными баллами
 * и обновлённым балансом, либо аккуратный экран ошибки.
 */
export function ScanOverlay() {
    const { phase, result, error, notice, scan, retry, reset, dismissNotice } = useScan();
    const { reload } = usePlayer();

    if (notice) {
        return (
            <Snackbar onClose={dismissNotice} layout="vertical">
                {notice}
            </Snackbar>
        );
    }

    if (phase === 'network-error') {
        return (
            <div className="pq-success" role="alert">
                <div className="pq-success__icon" style={{ background: 'rgba(198,142,196,0.25)', color: 'var(--pq-primary-dark)' }}>
                    <Icon28ErrorCircleOutline width={40} height={40} />
                </div>
                <div className="pq-success__points" style={{ fontSize: 20 }}>
                    Не удалось обработать QR
                </div>
                <div className="pq-success__caption">{error?.message ?? 'Проверьте соединение.'}</div>
                <div style={{ display: 'flex', gap: 8, justifyContent: 'center', marginTop: 16 }}>
                    <Button mode="secondary" size="l" onClick={retry}>
                        Повторить
                    </Button>
                    <Button size="l" onClick={reset}>
                        Закрыть
                    </Button>
                </div>
            </div>
        );
    }

    if (phase !== 'done' || !result) {
        return null;
    }

    const success = result.success && result.pointsAwarded > 0;

    if (!success) {
        return (
            <div className="pq-success">
                <div className="pq-success__icon" style={{ background: 'rgba(198,142,196,0.25)', color: 'var(--pq-primary-dark)' }}>
                    <Icon28ErrorCircleOutline width={40} height={40} />
                </div>
                <div className="pq-success__points" style={{ fontSize: 20 }}>
                    Баллы не начислены
                </div>
                <div className="pq-success__caption">{scanStatusText(result.status, result.pointsAwarded)}</div>
                <div style={{ marginTop: 16 }}>
                    <Button size="l" onClick={reset}>
                        Закрыть
                    </Button>
                </div>
            </div>
        );
    }

    return (
        <div className="pq-success" role="status" aria-live="polite">
            <div className="pq-success__icon">
                <Icon28CheckCircleFill width={44} height={44} />
            </div>
            <div className="pq-success__points">
                +{result.pointsAwarded} {pluralPoints(result.pointsAwarded)}
            </div>
            <div className="pq-success__caption">
                {result.activityName ? `${result.activityName} · ` : ''}
                Новый баланс: {result.newBalance} {pluralPoints(result.newBalance)}
            </div>
            <div style={{ display: 'flex', gap: 8, justifyContent: 'center', marginTop: 16 }}>
                <Button mode="secondary" size="l" onClick={reset}>
                    Закрыть
                </Button>
                <Button size="l" onClick={() => { reload(); void scan(); }}>
                    Сканировать ещё
                </Button>
            </div>
        </div>
    );
}
