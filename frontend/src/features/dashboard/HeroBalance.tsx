import { Button } from '@vkontakte/vkui';
import { Icon24Qr } from '@vkontakte/icons';
import { pluralPoints } from '../../shared/format';
import { usePlayer } from '../player/PlayerProvider';
import { useScan } from '../activity-scan/ScanProvider';

/**
 * Брендированная шапка главного экрана: название квеста, крупный баланс
 * и главная CTA «Сканировать QR-код».
 */
export function HeroBalance() {
    const { player, state } = usePlayer();
    const { scan, phase } = useScan();

    const balance = player?.balance ?? 0;
    const busy = phase === 'reading' || phase === 'scanning';

    return (
        <section className="pq-hero" aria-label="Баланс и основное действие">
            <div className="pq-hero__title">ParemoQuest</div>
            {state === 'loading' ? (
                <div className="pq-skeleton" style={{ height: 60, margin: '8px 0 16px', opacity: 0.35 }} />
            ) : (
                <>
                    <div className="pq-hero__balance" aria-live="polite">
                        {balance}
                    </div>
                    <div className="pq-hero__subtitle">{pluralPoints(balance)} на вашем счету</div>
                </>
            )}
            <Button
                className="pq-hero__cta"
                size="l"
                stretched
                mode="primary"
                loading={busy}
                disabled={busy}
                before={<Icon24Qr />}
                onClick={() => void scan()}
                style={{ background: '#ffffff', color: 'var(--pq-primary-dark)' }}
            >
                Сканировать QR-код
            </Button>
        </section>
    );
}
