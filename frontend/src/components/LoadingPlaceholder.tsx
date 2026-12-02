import { Placeholder, Spinner } from '@vkontakte/vkui';

/** Центрированный спиннер в фирменном цвете акцента. */
export function LoadingPlaceholder({ text = 'Загрузка…' }: { text?: string }) {
    return (
        <Placeholder>
            <div style={{ color: 'var(--vkui--color_icon_accent)' }}>
                <Spinner size="large" aria-label={text} />
            </div>
        </Placeholder>
    );
}
