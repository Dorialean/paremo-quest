import { useCallback, useEffect, useRef, useState } from 'react';
import { Button, Snackbar } from '@vkontakte/vkui';
import { Icon24Qr, Icon24StarsOutline, Icon24ExternalLinkOutline } from '@vkontakte/icons';
import { getAvailableActivities } from '../../api/activities';
import type { ActivityListItemResponse, ApiError } from '../../api/types';
import { pluralPoints } from '../../shared/format';
import { apiErrorText } from '../../shared/statusText';

type State = 'loading' | 'ready' | 'error';

interface AvailableTasksProps {
    /** Меняется после успешного скана — провоцирует перезагрузку списка. */
    reloadKey: number;
    /** Открыть нативный сканер (кнопка «Сканировать»). */
    onScan: () => void;
}

/**
 * Блок «Доступные задания»: активные задания, которые игрок ещё не выполнил.
 * Список приходит с бэкенда уже отфильтрованным по начислениям пользователя.
 */
export function AvailableTasks({ reloadKey, onScan }: AvailableTasksProps) {
    const [state, setState] = useState<State>('loading');
    const [items, setItems] = useState<ActivityListItemResponse[]>([]);
    const [error, setError] = useState<ApiError | null>(null);
    const [notice, setNotice] = useState<string | null>(null);
    const abortRef = useRef<AbortController | null>(null);

    const load = useCallback(async () => {
        abortRef.current?.abort();
        const controller = new AbortController();
        abortRef.current = controller;

        setState('loading');
        setError(null);

        try {
            const data = await getAvailableActivities(controller.signal);
            setItems(data);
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
    }, [load, reloadKey]);

    const closeNotice = useCallback(() => setNotice(null), []);

    if (state === 'error') {
        return (
            <div className="pq-card">
                <div className="pq-card__row">
                    <div className="pq-card__icon">
                        <Icon24Qr />
                    </div>
                    <div className="pq-card__body">
                        <div className="pq-card__title">Не удалось загрузить задания</div>
                        <div className="pq-card__desc">{apiErrorText(error)}</div>
                    </div>
                    <Button mode="secondary" size="m" onClick={load}>
                        Повторить
                    </Button>
                </div>
            </div>
        );
    }

    if (state === 'loading') {
        return (
            <>
                <div className="pq-skeleton pq-skeleton--card" />
                <div className="pq-skeleton pq-skeleton--card" />
            </>
        );
    }

    if (items.length === 0) {
        return (
            <div className="pq-card">
                <div className="pq-card__row">
                    <div className="pq-card__icon">
                        <Icon24StarsOutline />
                    </div>
                    <div className="pq-card__body">
                        <div className="pq-card__title">Все задания выполнены!</div>
                        <div className="pq-card__desc">
                            Вы собрали максимум баллов 🎉 Обменяйте их в магазине.
                        </div>
                    </div>
                </div>
            </div>
        );
    }

    return (
        <>
            {items.map((item) => (
                <div className="pq-card" key={item.id}>
                    <div className="pq-card__row">
                        <div className="pq-card__icon">
                            <Icon24Qr />
                        </div>
                        <div className="pq-card__body">
                            <div className="pq-card__title">{item.name}</div>
                            {item.description ? (
                                <div className="pq-card__desc">{item.description}</div>
                            ) : null}
                            {item.location && item.location !== item.name ? (
                                <div className="pq-card__desc">{item.location}</div>
                            ) : null}
                            {item.linkUrl ? (
                                <a
                                    className="pq-task__link"
                                    href={item.linkUrl}
                                    target="_blank"
                                    rel="noopener noreferrer"
                                    onClick={() => setNotice('Откройте ссылку и вернитесь, чтобы получить баллы.')}
                                >
                                    Перейти <Icon24ExternalLinkOutline width={14} height={14} />
                                </a>
                            ) : null}
                        </div>
                        <div className="pq-badge pq-badge--done">
                            +{item.points} {pluralPoints(item.points)}
                        </div>
                    </div>
                </div>
            ))}

            <div style={{ marginTop: 4, marginBottom: 8 }}>
                <Button size="l" stretched mode="secondary" before={<Icon24Qr />} onClick={onScan}>
                    Сканировать QR-код
                </Button>
            </div>

            {notice ? (
                <Snackbar onClose={closeNotice} layout="vertical">
                    {notice}
                </Snackbar>
            ) : null}
        </>
    );
}
