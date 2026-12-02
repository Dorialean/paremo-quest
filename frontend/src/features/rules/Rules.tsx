import { Group } from '@vkontakte/vkui';
import {
    Icon24InfoCircleOutline,
    Icon24GiftOutline,
    Icon24ClockOutline,
    Icon24LockOutline,
} from '@vkontakte/icons';

const RULES = [
    {
        icon: <Icon24InfoCircleOutline />,
        title: 'Баллы за задания',
        text: 'За каждое выполненное задание начисляются баллы. Одно задание можно выполнить только один раз.',
    },
    {
        icon: <Icon24GiftOutline />,
        title: 'Обмен на подарки',
        text: 'Баллы тратятся в магазине. Доступность подарка зависит от остатка, порога баллов и вашего баланса.',
    },
    {
        icon: <Icon24ClockOutline />,
        title: 'Бронь подарка',
        text: 'Бронь действует ограниченное время. Итоговое решение об истечении всегда принимает сервис.',
    },
    {
        icon: <Icon24LockOutline />,
        title: 'Только одна бронь',
        text: 'Один посетитель может иметь только одну активную бронь одновременно.',
    },
];

export function Rules() {
    return (
        <Group className="pq-clean pq-screen">
            {RULES.map((rule) => (
                <div className="pq-card" key={rule.title}>
                    <div className="pq-card__row">
                        <div className="pq-card__icon">{rule.icon}</div>
                        <div className="pq-card__body">
                            <div className="pq-card__title">{rule.title}</div>
                            <div className="pq-card__desc" style={{ whiteSpace: 'normal' }}>
                                {rule.text}
                            </div>
                        </div>
                    </div>
                </div>
            ))}
        </Group>
    );
}
